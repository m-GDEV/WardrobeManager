import type { AccessTokenResponse, ChangeNameRequest, ChangePasswordRequest, HttpValidationProblemDetails, LogInRequest, Me, RefreshLoginRequest, ServerVersion, SetUpRequest, SetUpStatus } from './api/types.gen';
import { apiVersion } from './api/version.gen';

export type Store = {
  get: (key: string) => string | null;
  set: (key: string, value: string) => void;
  remove: (key: string) => void;
};

/** The server answered, but not with what we asked for. The message can be shown to the user. */
export class ServerError extends Error {
  constructor(readonly status: number, message: string, readonly fields: Record<string, string> = {}) {
    super(message);
  }
}

/** There was no answer at all. */
export class NoConnection extends Error {
  constructor() {
    super("Can't reach the server. Check your connection and try again.");
  }
}

const TIMEOUT = 15_000;
const REFRESH_TOKEN = 'refreshToken';

type Options = {
  store: Store;
  address: () => string;
  /** The website logs in with a cookie, which the browser keeps. The phone keeps tokens. */
  useCookie: boolean;
  fetch?: typeof fetch;
  now?: () => number;
  /** Something on the server changed. */
  changed?: () => void;
};

export function createClient({ store, address, useCookie, fetch: sendNow = fetch, now = Date.now, changed = () => {} }: Options) {
  let access = { token: '', until: 0 };
  let renewing: Promise<string> | undefined;

  async function call(path: string, init: RequestInit = {}, body?: object): Promise<Response> {
    const stop = new AbortController();
    const timer = setTimeout(() => stop.abort(), TIMEOUT);
    try {
      return await sendNow(address() + path, {
        ...(body && { method: 'POST', body: JSON.stringify(body) }),
        ...init,
        headers: { 'Api-Version': String(apiVersion), ...init.headers, ...(body && { 'Content-Type': 'application/json' }) },
        credentials: useCookie ? 'include' : 'omit',
        signal: stop.signal,
      });
    } catch {
      throw new NoConnection();
    } finally {
      clearTimeout(timer);
    }
  }

  async function check(response: Response): Promise<Response> {
    if (response.ok) return response;
    const problem: HttpValidationProblemDetails = await response.json().catch(() => ({}));
    // The server names fields the C# way, such as Name instead of name.
    const fields = Object.fromEntries(Object.entries(problem.errors ?? {})
      .map(([field, messages]) => [field.charAt(0).toLowerCase() + field.slice(1), messages[0] ?? '']));
    const message = Object.values(fields)[0] ?? problem.detail ?? `The server answered with error ${response.status}.`;
    throw new ServerError(response.status, message, fields);
  }

  function keep(tokens: AccessTokenResponse) {
    // Renew a little early, so a token doesn't run out on its way to the server.
    access = { token: tokens.accessToken, until: now() + (tokens.expiresIn - 30) * 1000 };
    store.set(REFRESH_TOKEN, tokens.refreshToken);
    return access.token;
  }

  function forget() {
    access = { token: '', until: 0 };
    store.remove(REFRESH_TOKEN);
  }

  /** Requests that run out at the same moment share one renewal. */
  function renew(): Promise<string> {
    renewing ??= (async () => {
      const refreshToken = store.get(REFRESH_TOKEN) ?? '';
      const response = await call('/api/refresh', {}, { refreshToken } satisfies RefreshLoginRequest);
      // Only a clear no ends the login. A server that is down or restarting doesn't.
      if (response.status === 400 || response.status === 401) {
        // Changing the password in the meantime gave us a new login, so that one stays.
        if (store.get(REFRESH_TOKEN) !== refreshToken && access.token) return access.token;
        forget();
      }
      return keep(await (await check(response)).json());
    })().finally(() => { renewing = undefined; });
    return renewing;
  }

  /** What proves the login in a request. The browser adds its cookie by itself. */
  async function loginHeaders(): Promise<Record<string, string>> {
    if (useCookie) return {};
    return { Authorization: `Bearer ${access.token !== '' && now() < access.until ? access.token : await renew()}` };
  }

  async function withLogin(request: (login: Record<string, string>) => Promise<Response>): Promise<Response> {
    const before = access.token;
    let response = await request(await loginHeaders());
    // The server can refuse a token early, for example after it lost its keys.
    if (response.status === 401 && !useCookie && access.token === before) response = await request({ Authorization: `Bearer ${await renew()}` });
    return check(response);
  }

  async function get<T>(path: string): Promise<T> {
    return (await withLogin((login) => call(path, { headers: login }))).json();
  }

  async function change(request: Parameters<typeof withLogin>[0]) {
    const response = await withLogin(request);
    changed();
    return response;
  }

  const send = (method: 'POST' | 'PUT') => (path: string, body: object = {}) => change((login) => call(path, { method, headers: login }, body));
  const post = send('POST');
  const put = send('PUT');
  const remove = async (path: string) => { await change((login) => call(path, { method: 'DELETE', headers: login })); };

  /** Sending a photo works differently on the phone and in a browser, so the caller does that part. */
  async function upload(path: string, transfer: (url: string, headers: Record<string, string>) => Promise<Response>) {
    return change(async (login) => {
      try {
        return await transfer(address() + path, { 'Api-Version': String(apiVersion), ...login });
      } catch {
        throw new NoConnection();
      }
    });
  }

  return {
    get,
    post,
    put,
    remove,
    upload,
    loginHeaders,
    urlOf: (path: string) => address() + path,
    address,
    forget,
    mayBeLoggedIn: () => useCookie || store.get(REFRESH_TOKEN) !== null,
    getVersion: async (): Promise<ServerVersion> => (await check(await call('/api/version'))).json(),
    async isSetUpNeeded() {
      const status: SetUpStatus = await (await check(await call('/api/setup'))).json();
      return status.isNeeded;
    },
    setUp: async (account: SetUpRequest) => { await check(await call('/api/setup', {}, account)); },
    async logIn(email: string, password: string) {
      const response = await check(await call('/api/login', {}, { email, password, useCookie } satisfies LogInRequest));
      if (!useCookie) keep(await response.json());
    },
    changeName: async (change: ChangeNameRequest): Promise<Me> => (await put('/api/me/name', change)).json(),
    /** The server logs out every other device, and gives this one a new login. */
    async changePassword(change: ChangePasswordRequest) {
      const response = await put('/api/me/password', change);
      if (!useCookie) keep(await response.json());
    },
    async logOut() {
      if (useCookie) await check(await call('/api/logout', { method: 'POST' }));
      forget();
    },
  };
}
