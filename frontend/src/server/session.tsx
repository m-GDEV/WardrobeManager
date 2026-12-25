import { createContext, use, useCallback, useEffect, useMemo, useState, type PropsWithChildren } from 'react';
import { Platform } from 'react-native';
import { findServer } from './address';
import type { ChangeNameRequest, Me, SetUpRequest } from './api/types.gen';
import { createClient, ServerError } from './client';
import { store } from './store';
import { compareVersions } from './version';

const ADDRESS = 'serverAddress';
export const isWeb = Platform.OS === 'web';

// The website is hosted by its own server. While developing it runs separately, so the address is passed in.
const address = () => (isWeb ? (process.env.EXPO_PUBLIC_SERVER_URL ?? '') : (store.get(ADDRESS) ?? ''));

export const server = createClient({ store, address, useCookie: isWeb });

type State =
  | { at: 'starting' | 'connect' | 'setUp' | 'logIn' }
  | { at: 'noAnswer'; message: string }
  | { at: 'appTooOld' | 'serverTooOld' }
  | { at: 'home'; me: Me; isUpdateAvailable: boolean };

async function findState(): Promise<State> {
  if (!isWeb && !address()) return { at: 'connect' };
  try {
    const fit = compareVersions(await server.getVersion());
    if (fit === 'appTooOld' || fit === 'serverTooOld') return { at: fit };

    if (server.mayBeLoggedIn()) {
      try {
        return { at: 'home', me: await server.get<Me>('/api/me'), isUpdateAvailable: fit === 'updateAvailable' };
      } catch (error) {
        if (!(error instanceof ServerError && [400, 401].includes(error.status))) throw error;
      }
    }
    return { at: (await server.isSetUpNeeded()) ? 'setUp' : 'logIn' };
  } catch (error) {
    return { at: 'noAnswer', message: messageOf(error) };
  }
}

export const messageOf = (error: unknown) => (error instanceof Error ? error.message : 'Something went wrong.');

function useSessionValue() {
  const [state, setState] = useState<State>({ at: 'starting' });
  const refresh = useCallback(async () => setState(await findState()), []);
  useEffect(() => {
    let current = true;
    void findState().then((next) => { if (current) setState(next); });
    return () => { current = false; };
  }, []);

  return useMemo(() => ({
    state,
    refresh,
    canChangeServer: !isWeb,
    serverAddress: address(),
    async connect(address: string) {
      // A login belongs to one server, so never send it to another.
      if (address !== store.get(ADDRESS)) server.forget();
      store.set(ADDRESS, address);
      await refresh();
    },
    findServer: (typed: string) => findServer(typed),
    changeServer: () => setState({ at: 'connect' }),
    async setUp(account: SetUpRequest) {
      try {
        await server.setUp(account);
        await server.logIn(account.email, account.password);
      } catch (error) {
        // Someone else was first, so the login screen is next.
        if (!(error instanceof ServerError && error.status === 409)) throw error;
      }
      await refresh();
    },
    async logIn(email: string, password: string) {
      await server.logIn(email, password);
      await refresh();
    },
    async changeName(change: ChangeNameRequest) {
      const me = await server.changeName(change);
      setState((now) => (now.at === 'home' ? { ...now, me } : now));
    },
    async removeBackgroundsByDefault(removeByDefault: boolean) {
      const me: Me = await (await server.put('/api/me/backgrounds', { removeByDefault })).json();
      setState((now) => (now.at === 'home' ? { ...now, me } : now));
    },
    async logOut() {
      await server.logOut();
      await refresh();
    },
  }), [state, refresh]);
}

const SessionContext = createContext<ReturnType<typeof useSessionValue> | null>(null);

export function SessionProvider({ children }: PropsWithChildren) {
  return <SessionContext value={useSessionValue()}>{children}</SessionContext>;
}

export function useSession() {
  const session = use(SessionContext);
  if (!session) throw new Error('useSession needs a SessionProvider above it');
  return session;
}
