import { beforeEach, expect, it, vi } from 'vitest';

const { files, saved, downloads } = vi.hoisted(() => ({ files: new Set<string>(), saved: new Map<string, string>(), downloads: { asked: [] as string[], fail: '' } }));

vi.mock('./store', () => ({ store: { get: (key: string) => saved.get(key) ?? null, set: (key: string, value: string) => saved.set(key, value), remove: (key: string) => saved.delete(key) } }));
// Only the parts of the phone's files that are used.
vi.mock('expo-file-system', () => {
  class File {
    uri: string;
    constructor(folder: { uri: string } | string, name: string) { this.uri = `${typeof folder === 'string' ? folder : folder.uri}/${name}`; }
    get name() { return this.uri.split('/').pop()!; }
    get exists() { return files.has(this.uri); }
    delete() { files.delete(this.uri); }
    async move(to: File) { files.delete(this.uri); files.add(to.uri); }
    static async downloadFileAsync(url: string, to: File) {
      downloads.asked.push(url);
      if (downloads.fail && url.includes(downloads.fail)) throw new Error('No connection');
      files.add(to.uri);
    }
  }
  class Directory {
    uri: string;
    constructor(parent: string, name: string) { this.uri = `${parent}/${name}`; }
    get exists() { return files.has(this.uri); }
    create() { files.add(this.uri); }
    list() { return [...files].filter((uri) => uri.startsWith(`${this.uri}/`)).map((uri) => new File(this, uri.split('/').pop()!)); }
    delete() { for (const uri of [...files]) if (uri.startsWith(this.uri)) files.delete(uri); }
  }
  return { File, Directory, Paths: { document: 'doc', cache: 'cache' } };
});

let items: { id: string; photoId: string; background: string }[];
const server = {
  get: async <T>(path: string) => (path === '/api/items' ? items : path === '/api/me' ? { name: 'Sam' } : []) as T,
  urlOf: (path: string) => path,
  loginHeaders: async () => ({}),
};
const shirt = { id: 'shirt', photoId: 'p1', background: 'notRequested' };
const jeans = { id: 'jeans', photoId: 'p2', background: 'done' };
/** The app was closed and opened again. */
const openApp = async () => { vi.resetModules(); return (await import('./offline')).offline; };

beforeEach(() => {
  files.clear();
  saved.clear();
  downloads.asked = [];
  downloads.fail = '';
  items = [shirt, jeans];
});

it('still has everything after the app was closed', async () => {
  await (await openApp()).update(server);
  const offline = await openApp();
  expect(offline.answer('/api/items')).toEqual([shirt, jeans]);
  expect(offline.photo('p1', 'small')).toBe('doc/offline-photos/p1-small');
  expect(offline.photo('p2', 'small-cutout')).toBe('doc/offline-photos/p2-small-cutout');
  expect(offline.photo('p2', 'small')).toBeUndefined();
});

it('only downloads new photos, and removes those that are no longer needed', async () => {
  const offline = await openApp();
  await offline.update(server);
  downloads.asked = [];
  items = [jeans, { id: 'hat', photoId: 'p3', background: 'notRequested' }];
  await offline.update(server);
  expect(downloads.asked).toEqual(['/api/photos/p3/small']);
  expect([...files]).toEqual(['doc/offline-photos', 'doc/offline-photos/p2-small-cutout', 'doc/offline-photos/p3-small']);
});

it('continues after the connection was lost', async () => {
  const offline = await openApp();
  downloads.fail = 'p2';
  await offline.update(server);
  expect(offline.photo('p2', 'small-cutout')).toBeUndefined();
  downloads.fail = '';
  downloads.asked = [];
  await offline.update(server);
  expect(downloads.asked).toEqual(['/api/photos/p2/small-cutout']);
});

it('makes a new copy when something changed in the meantime', async () => {
  const offline = await openApp();
  const first = offline.update({ ...server, loginHeaders: async () => { items = [jeans]; void offline.update(server); return {}; } });
  await first;
  expect(offline.answer('/api/items')).toEqual([jeans]);
});

it('leaves nothing behind after logging out, also when it was still busy', async () => {
  const offline = await openApp();
  await offline.update(server);
  offline.clear();
  expect([files.size, saved.size, offline.answer('/api/items')]).toEqual([0, 0, undefined]);

  const busy = offline.update({ ...server, loginHeaders: async () => { offline.clear(); return {}; } });
  await busy;
  expect(saved.size).toBe(0);
  expect([...files]).toEqual([]);
});
