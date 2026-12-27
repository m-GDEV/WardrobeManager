import { Directory, File, Paths } from 'expo-file-system';
import { dayOf } from '../days';
import type { createClient } from './client';
import { answerFrom, makeCopy, photosOf, readCopy, type Copy } from './copy';
import { store } from './store';

const COPY = 'offlineCopy';
const folder = () => new Directory(Paths.document, 'offline-photos');
const nameOf = (id: string, version: string) => `${id}-${version}`;

let copy: Copy | undefined;
let photos: Set<string> | undefined;
let isBusy = false;
/** Something changed while the copy was being made. */
let isOld = false;
/** Goes up when the copy is removed, so an update that's still running can't bring it back. */
let turn = 0;

const read = () => (copy ??= readCopy(store.get(COPY)));
const savedPhotos = () => (photos ??= new Set(folder().exists ? folder().list().map((file) => file.name) : []));

type Server = Pick<ReturnType<typeof createClient>, 'get' | 'urlOf' | 'loginHeaders'>;

/** The phone's own copy of the closet, small photos, outfits and plans. */
export const offline = {
  answer: (path: string): unknown => {
    const now = read();
    return now && answerFrom(now, path);
  },

  /** The address of a photo on this phone. */
  photo: (id: string, version: string) => (savedPhotos().has(nameOf(id, version)) ? new File(folder(), nameOf(id, version)).uri : undefined),

  async update(server: Server): Promise<void> {
    if (isBusy) {
      isOld = true;
      return;
    }
    isBusy = true;
    isOld = false;
    const mine = turn;
    try {
      const next = await makeCopy(server.get, dayOf(new Date()));
      if (mine !== turn) return;
      copy = next;
      store.set(COPY, JSON.stringify(next));

      if (!folder().exists) folder().create({ intermediates: true });
      const needed = photosOf(next);
      const names = new Set(needed.map(({ id, version }) => nameOf(id, version)));
      for (const file of folder().list()) {
        if (names.has(file.name)) continue;
        savedPhotos().delete(file.name);
        file.delete();
      }
      for (const { id, version } of needed) {
        const name = nameOf(id, version);
        if (savedPhotos().has(name)) continue;
        // Moved when it's complete, because the app can close at any moment.
        const part = new File(Paths.cache, `${name}.part`);
        if (part.exists) part.delete();
        await File.downloadFileAsync(server.urlOf(`/api/photos/${id}/${version}`), part, { headers: await server.loginHeaders() });
        if (mine !== turn) {
          part.delete();
          return;
        }
        await part.move(new File(folder(), name));
        savedPhotos().add(name);
      }
    } catch {
      // The copy from before stays. The next update continues where this one stopped.
    } finally {
      isBusy = false;
    }
    if (isOld) await offline.update(server);
  },

  clear() {
    turn++;
    copy = undefined;
    photos = undefined;
    store.remove(COPY);
    if (folder().exists) folder().delete();
  },
};
