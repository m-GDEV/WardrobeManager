import { createContext, use, useCallback, useEffect, useMemo, useState, type PropsWithChildren } from 'react';
import { Platform } from 'react-native';
import { createClient, ServerError, type Account, type Me } from './client';
import { store } from './store';

const ADDRESS = 'serverAddress';
const isWeb = Platform.OS === 'web';

// The website is hosted by its own server. While developing it runs separately, so the address is passed in.
const address = () => (isWeb ? (process.env.EXPO_PUBLIC_SERVER_URL ?? '') : (store.get(ADDRESS) ?? ''));

export const server = createClient({ store, address, useCookie: isWeb });

type State =
  | { at: 'starting' | 'connect' | 'setUp' | 'logIn' }
  | { at: 'noAnswer'; message: string }
  | { at: 'home'; me: Me };

async function findState(): Promise<State> {
  if (!isWeb && !address()) return { at: 'connect' };
  try {
    if (server.mayBeLoggedIn()) {
      try {
        return { at: 'home', me: await server.get<Me>('/api/me') };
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
    async connect(typed: string) {
      const trimmed = typed.trim().replace(/\/+$/, '');
      const before = store.get(ADDRESS);
      store.set(ADDRESS, /^https?:\/\//i.test(trimmed) ? trimmed : `http://${trimmed}`);
      try {
        await server.isSetUpNeeded();
      } catch (error) {
        if (before) store.set(ADDRESS, before); else store.remove(ADDRESS);
        throw error;
      }
      // A login belongs to one server, so never send it to another.
      if (before !== store.get(ADDRESS)) server.forget();
      await refresh();
    },
    changeServer: () => setState({ at: 'connect' }),
    async setUp(account: Account) {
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
