import { ServerError } from '../server/client';

/** One photo on its way to the server. Its id goes along, so sending it twice never adds it twice. */
export type Upload = { id: string; name: string; server: string; problem?: string; /** Set when the photo belongs to an item that already exists. */ itemId?: string; /** The server already has this photo. */ isDuplicate?: boolean; allowDuplicate?: boolean; removeBackground?: boolean; /** The user is only thinking of buying it. */ isConsidering?: boolean };

export const pathOf = ({ id, itemId, allowDuplicate, removeBackground, isConsidering }: Upload) =>
  `/api/uploads/${id}?allowDuplicate=${!!allowDuplicate}&removeBackground=${!!removeBackground}&isConsidering=${!!isConsidering}${itemId ? `&itemId=${itemId}` : ''}`;

/** Where the photos wait. On the phone that's storage, so they survive closing the app. */
export type Place = {
  read: () => Upload[];
  write: (uploads: Upload[]) => void;
  send: (upload: Upload) => Promise<Response>;
  discard: (upload: Upload) => void;
};

export type Progress = { uploads: Upload[]; sending?: string; added: number; pause: string };

const RETRY = 30_000;

/** Problems that go away by themselves or with a new login. Any other refusal is about the photo. */
const isTemporary = (error: unknown) =>
  !(error instanceof ServerError) || error.status >= 500 || [401, 408, 426, 429].includes(error.status);

export function createQueue(place: Place, server: () => string) {
  const listeners = new Set<() => void>();
  let isRunning = false;
  let retry: ReturnType<typeof setTimeout> | undefined;
  let progress: Progress = { uploads: place.read(), added: 0, pause: '' };

  function update(change: Partial<Progress>) {
    if (change.uploads) place.write(change.uploads);
    progress = { ...progress, ...change };
    listeners.forEach((listener) => listener());
  }

  const without = (id: string) => progress.uploads.filter((upload) => upload.id !== id);

  const replace = (changed: Upload) => update({ uploads: progress.uploads.map((upload) => (upload.id === changed.id ? changed : upload)) });

  /** Sends one photo at a time, until none is left or the server can't be reached. */
  async function run() {
    if (isRunning) return;
    isRunning = true;
    clearTimeout(retry);
    try {
      for (;;) {
        const next = progress.uploads.find((upload) => !upload.problem && upload.server === server());
        if (!next) break;
        update({ sending: next.id, pause: '' });
        try {
          await place.send(next);
        } catch (error) {
          if (isTemporary(error)) throw error;
          const isDuplicate = error instanceof ServerError && error.status === 409;
          replace({ ...next, problem: (error as Error).message, isDuplicate });
          continue;
        }
        update({ uploads: without(next.id), added: progress.added + 1 });
        place.discard(next);
      }
      update({ sending: undefined, pause: '' });
    } catch (error) {
      update({ sending: undefined, pause: error instanceof Error ? error.message : 'Something went wrong.' });
      retry = setTimeout(() => void run(), RETRY);
    } finally {
      isRunning = false;
    }
  }

  return {
    run,
    add(uploads: Upload[]) {
      update({ uploads: [...progress.uploads, ...uploads] });
      void run();
    },
    addAnyway(upload: Upload) {
      replace({ ...upload, problem: undefined, isDuplicate: undefined, allowDuplicate: true });
      void run();
    },
    remove(upload: Upload) {
      update({ uploads: without(upload.id) });
      place.discard(upload);
    },
    read: () => progress,
    subscribe(listener: () => void) {
      listeners.add(listener);
      return () => { listeners.delete(listener); };
    },
  };
}
