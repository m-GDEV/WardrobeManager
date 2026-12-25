import { useCallback, useEffect, useRef, useState } from 'react';
import { ServerError } from './client';
import { messageOf, server, useSession } from './session';

/**
 * Loads something from the server. When loading again fails, the old data stays, so a screen can
 * show a bar above it instead of losing everything.
 */
export function useLoad<T>(path: string) {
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

  useEffect(() => {
    const turns = latest;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- it only sets state after the server answers
    void load();
    return () => { turns.current++; };
  }, [load]);

  return { data, problem, load };
}
