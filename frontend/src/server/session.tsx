import { createContext, use, useCallback, useEffect, useMemo, useState, type PropsWithChildren } from 'react';
import { AppState, Platform } from 'react-native';
import { findServer } from './address';
import type { ChangeNameRequest, Me, SetUpRequest } from './api/types.gen';
import { createClient, NoConnection, ServerError } from './client';
import { offline } from './offline';
import { onCrash } from './onCrash';
import { createReports } from './reports';
import { store } from './store';
import { compareVersions } from './version';

const ADDRESS = 'serverAddress';
export const isWeb = Platform.OS === 'web';

// The website is hosted by its own server. While developing it runs separately, so the address is passed in.
const address = () => (isWeb ? (process.env.EXPO_PUBLIC_SERVER_URL ?? '') : (store.get(ADDRESS) ?? ''));

let update: ReturnType<typeof setTimeout> | undefined;
/** Waits a moment, because changes often come in groups. */
function updateCopy(delay = 5000) {
  clearTimeout(update);
  update = setTimeout(() => void offline.update(server), delay);
}

export const server = createClient({ store, address, useCookie: isWeb, changed: updateCopy });

export const reports = createReports(store, (report) => server.post('/api/problems', report));
onCrash(reports.add);

/** Without an answer from the server, the user can still look around in what the phone kept. */
function stateFromCopy(): State | undefined {
  const me = server.mayBeLoggedIn() ? (offline.answer('/api/me') as Me | undefined) : undefined;
  return me && { at: 'home', me, isUpdateAvailable: false };
}

export const isOffline = (error: unknown) => error instanceof NoConnection || (error instanceof ServerError && error.status >= 500);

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
        const me = await server.get<Me>('/api/me');
        updateCopy(1000);
        return { at: 'home', me, isUpdateAvailable: fit === 'updateAvailable' };
      } catch (error) {
        if (!(error instanceof ServerError && [400, 401].includes(error.status))) throw error;
      }
    }
    offline.clear();
    return { at: (await server.isSetUpNeeded()) ? 'setUp' : 'logIn' };
  } catch (error) {
    return (isOffline(error) && stateFromCopy()) || { at: 'noAnswer', message: messageOf(error) };
  }
}

export const messageOf = (error: unknown) => (error instanceof Error ? error.message : 'Something went wrong.');

function useSessionValue() {
  const [state, setState] = useState<State>({ at: 'starting' });
  const refresh = useCallback(async () => setState(await findState()), []);
  useEffect(() => {
    let current = true;
    void findState().then((next) => { if (current) setState(next); });
    // No connection can take long to notice. The answer still counts when it comes later.
    const slow = setTimeout(() => setState((now) => (now.at === 'starting' ? (stateFromCopy() ?? now) : now)), 2500);
    return () => { current = false; clearTimeout(slow); };
  }, []);
  const isHome = state.at === 'home';
  const isStarting = state.at === 'starting';
  useEffect(() => {
    // Only a logout stops the reports. When a screen breaks, all of this disappears, and that's exactly when they are needed.
    if (!isHome && !isStarting) reports.stop();
  }, [isHome, isStarting]);
  useEffect(() => {
    if (!isHome) return;
    reports.start();
    const opened = AppState.addEventListener('change', (now) => { if (now !== 'active') return;
      updateCopy(1000);
      reports.start();
    });
    return () => opened.remove();
  }, [isHome]);

  return useMemo(() => ({
    state,
    refresh,
    canChangeServer: !isWeb,
    serverAddress: address(),
    async connect(address: string) {
      // A login belongs to one server, so never send it to another.
      if (address !== store.get(ADDRESS)) {
        server.forget();
        offline.clear();
      }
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
    async checkForUpdates(checkForUpdates: boolean) {
      const me: Me = await (await server.put('/api/me/updates', { checkForUpdates })).json();
      setState((now) => (now.at === 'home' ? { ...now, me } : now));
    },
    async finishTutorial() {
      setState((now) => (now.at === 'home' ? { ...now, me: { ...now.me, hasSeenTutorial: true } } : now));
      // Without a connection it shows once more next time, which is better than being stuck in it.
      await server.post('/api/me/tutorial', {}).catch(() => undefined);
    },
    async logOut() {
      await server.logOut();
      offline.clear();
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
