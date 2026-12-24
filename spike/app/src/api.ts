import { isWeb, store } from './platform';

export type Photo = { id: string; width: number; height: number };
type Tokens = { accessToken: string; refreshToken: string; expiresIn: number };

export class LoggedOut extends Error {}

export const serverUrl = () => (isWeb ? '' : (store.get('server') ?? ''));

let access = { token: '', until: 0 };
let refreshing: Promise<string> | undefined;

function keep(tokens: Tokens) {
  access = { token: tokens.accessToken, until: Date.now() + tokens.expiresIn * 1000 };
  store.set('refreshToken', tokens.refreshToken);
  return access.token;
}

const post = (path: string, body: object) =>
  fetch(serverUrl() + path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });

export async function login(password: string) {
  const answer = await post('/api/login', { password, useCookie: isWeb });
  if (answer.status === 401) throw new Error('Wrong password');
  if (!answer.ok) throw new Error(`The server answered ${answer.status}`);
  if (!isWeb) keep(await answer.json());
}

/** The token for the next request, renewed when it has run out. The website uses its cookie instead. */
export async function freshToken(force = false): Promise<string> {
  if (isWeb) return '';
  if (!force && Date.now() < access.until - 5000) return access.token;
  refreshing ??= (async () => {
    const answer = await post('/api/refresh', { refreshToken: store.get('refreshToken') ?? '' });
    if (answer.status === 401) { store.remove('refreshToken'); throw new LoggedOut('Log in again'); }
    if (!answer.ok) throw new Error(`The server answered ${answer.status}`);
    return keep(await answer.json());
  })().finally(() => { refreshing = undefined; });
  return refreshing;
}

export const headersFor = (token: string): Record<string, string> => (token ? { Authorization: `Bearer ${token}` } : {});

export async function getPhotos(): Promise<Photo[]> {
  const answer = await fetch(`${serverUrl()}/api/photos`, { headers: headersFor(await freshToken()) });
  if (answer.status === 401) throw new LoggedOut('Log in again');
  if (!answer.ok) throw new Error(`The server answered ${answer.status}`);
  return answer.json();
}
