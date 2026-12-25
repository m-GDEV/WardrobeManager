import { useFocusEffect } from 'expo-router';
import { useCallback, useRef, useState } from 'react';
import { ServerError } from './client';
import { messageOf, server, useSession } from './session';

/**
 * Loads something from the server, each time the user opens the screen. When loading again fails, the old data stays, so a screen can
 * show a bar above it instead of losing everything. A new version loads it again.
 */
export function useLoad<T>(path: string, version = 0) {
  const { refresh } = useSession();
  const [data, setData] = useState<T>();
  const [problem, setProblem] = useState('');
  const latest = useRef(0);

  const load = useCallback(async () => {
    const turn = ++latest.current;
    try {
      const answer = await server.get<T>(path);
      if (turn !== latest.current) return;
      setData(answer);
      setProblem('');
    } catch (error) {
      if (turn !== latest.current) return;
      // The login ended, or the versions no longer fit. The session knows which screen comes next.
      if (error instanceof ServerError && [401, 426].includes(error.status)) await refresh();
      else setProblem(messageOf(error));
    }
  }, [path, refresh]);

  useFocusEffect(useCallback(() => {
    const turns = latest;
    void load();
    return () => { turns.current++; };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- a new version has to load again
  }, [load, version]));

  return { data, problem, load };
}

/** Loads again every few seconds, for something the server is still working on. */
export function useReloadWhile(isBusy: boolean, load: () => Promise<void>) {
  useFocusEffect(useCallback(() => {
    if (!isBusy) return;
    const timer = setInterval(() => void load(), 2500);
    return () => clearInterval(timer);
  }, [isBusy, load]));
}
