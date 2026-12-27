import { useFocusEffect } from 'expo-router';
import { useCallback, useRef, useState } from 'react';
import { ServerError } from './client';
import { offline } from './offline';
import { isOffline, messageOf, reports, server, useSession } from './session';

/**
 * Loads something from the server, each time the user opens the screen. When loading again fails, the old data stays, so a screen can
 * show a bar above it instead of losing everything. A new version loads it again.
 * Without a connection it uses the phone's copy. A form needs fresh data, because saving old data would undo newer changes.
 */
export function useLoad<T>(path: string, version = 0, { isForm = false } = {}) {
  const { refresh } = useSession();
  const [data, setData] = useState<T>();
  const [problem, setProblem] = useState('');
  const latest = useRef(0);
  /** What the data is about. The path can change, for example to another week. */
  const loaded = useRef('');

  const load = useCallback(async () => {
    const turn = ++latest.current;
    const copy = isForm ? undefined : (offline.answer(path) as T | undefined);
    // No connection can take long to notice.
    const slow = setTimeout(() => {
      if (turn !== latest.current || !copy || loaded.current === path) return;
      loaded.current = path;
      setData(copy);
    }, 2000);
    try {
      const answer = await server.get<T>(path);
      if (turn !== latest.current) return;
      loaded.current = path;
      setData(answer);
      setProblem('');
    } catch (error) {
      reports.add(error);
      if (turn !== latest.current) return;
      // The login ended, or the versions no longer fit. The session knows which screen comes next.
      if (error instanceof ServerError && [401, 426].includes(error.status)) await refresh();
      else {
        if (loaded.current !== path) setData(copy);
        loaded.current = path;
        setProblem(copy && isOffline(error) ? 'No connection. You can look around, but not change anything.' : messageOf(error));
      }
    } finally {
      clearTimeout(slow);
    }
  }, [path, refresh, isForm]);

  useFocusEffect(useCallback(() => {
    const turns = latest;
    void load();
    return () => { turns.current++; };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- a new version has to load again
  }, [load, version]));

  return { data, problem, load };
}

type Loaded = { data: unknown; problem: string; load: () => Promise<void> };

/** A page that needs several things can't show much while one of them is missing. This says what went wrong, and tries again. */
export function failedOf(...loads: Loaded[]) {
  return {
    failed: loads.find(({ data, problem }) => data === undefined && problem)?.problem ?? '',
    retry: () => loads.forEach(({ problem, load }) => { if (problem) void load(); }),
  };
}

/** Loads again every few seconds, for something the server is still working on. */
export function useReloadWhile(isBusy: boolean, load: () => Promise<void>) {
  useFocusEffect(useCallback(() => {
    if (!isBusy) return;
    const timer = setInterval(() => void load(), 2500);
    return () => clearInterval(timer);
  }, [isBusy, load]));
}
