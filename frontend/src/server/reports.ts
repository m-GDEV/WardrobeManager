import type { ReportProblemRequest } from './api/types.gen';
import { zReportProblemRequest } from './api/zod.gen';
import { NoConnection, ServerError, type Store } from './client';

const WAITING = 'waitingProblems';
/** How many wait on the device at most. The oldest go first. */
const MAX = 100;

/**
 * Collects what goes wrong in the app and sends it to the server's log. It waits on the device until there is a login and a connection,
 * and after a crash until the app opens again.
 */
export function createReports(store: Store, send: (report: ReportProblemRequest) => Promise<unknown>) {
  /** One error can arrive here in two ways, and that's still one problem. */
  const seen = new WeakSet<object>();
  let isReady = false;
  let isBusy = false;

  function read(): ReportProblemRequest[] {
    try {
      return JSON.parse(store.get(WAITING) ?? '[]');
    } catch {
      return [];
    }
  }

  const write = (reports: ReportProblemRequest[]) => (reports.length > 0 ? store.set(WAITING, JSON.stringify(reports)) : store.remove(WAITING));

  async function sendAll() {
    if (!isReady || isBusy) return;
    isBusy = true;
    try {
      for (let next = read()[0]; next; next = read()[0]) {
        try {
          await send(next);
        } catch (error) {
          // Trying again only helps when it's about the connection or the login.
          if (!(error instanceof ServerError && error.status === 400)) return;
        }
        write(read().slice(1));
      }
    } finally {
      isBusy = false;
    }
  }

  return {
    /** Keeps every occurrence, also when the same thing went wrong before. Only for mistakes in the app: the user already sees answers from the server, which keeps its own log. */
    add(error: unknown) {
      if (error instanceof ServerError || error instanceof NoConnection) return;
      if (error instanceof Object) {
        if (seen.has(error)) return;
        seen.add(error);
      }
      const { message, stack } = error instanceof Error ? error : { message: String(error), stack: undefined };
      const report = { severity: 'error', message: message.trim().slice(0, 500) || 'Something went wrong.', details: stack?.slice(0, 8000) || null } as const;
      if (!zReportProblemRequest.safeParse(report).success) return;
      write([...read(), report].slice(-MAX));
      void sendAll();
    },
    /** Call this after login. */
    start() { isReady = true; void sendAll(); },
    stop() { isReady = false; },
  };
}
