import { AppState } from 'react-native';
import { randomUUID } from 'expo-crypto';
import { Directory, File, Paths, UploadType } from 'expo-file-system';
import * as ImagePicker from 'expo-image-picker';
import { openDatabaseSync } from 'expo-sqlite';
import Storage from 'expo-sqlite/kv-store';
import { freshToken, serverUrl, type Photo } from './api';

export type QueueCount = { waiting: number; done: number; failed: number; note: string };

export const isWeb = false;
export const store = {
  get: (key: string) => Storage.getItemSync(key),
  set: (key: string, value: string) => Storage.setItemSync(key, value),
  remove: (key: string) => { Storage.removeItemSync(key); },
};

const db = openDatabaseSync('queue.db');
db.execSync(`CREATE TABLE IF NOT EXISTS upload (
  id TEXT PRIMARY KEY, file TEXT NOT NULL, state TEXT NOT NULL DEFAULT 'waiting', note TEXT NOT NULL DEFAULT '')`);

const folder = (name: string) => {
  const directory = new Directory(Paths.document, name);
  if (!directory.exists) directory.create({ intermediates: true });
  return directory;
};

let listener: ((count: QueueCount) => void) | undefined;
let note = '';
let running = false;

export function countQueue(): QueueCount {
  const rows = db.getAllSync<{ state: string; n: number }>('SELECT state, count(*) AS n FROM upload GROUP BY state');
  const of = (state: string) => rows.find((row) => row.state === state)?.n ?? 0;
  return { waiting: of('waiting'), done: of('done'), failed: of('failed'), note };
}
const tell = (text = note) => { note = text; listener?.(countQueue()); };
export function onQueue(next: (count: QueueCount) => void) {
  listener = next;
  next(countQueue());
  return () => { listener = undefined; };
}

export async function pickPhotos() {
  const picked = await ImagePicker.launchImageLibraryAsync({ mediaTypes: ['images'], allowsMultipleSelection: true, quality: 1 });
  if (picked.canceled) return;
  // The picker hands out temporary copies, so keep our own before uploading.
  for (const asset of picked.assets) {
    const id = randomUUID();
    await new File(asset.uri).copy(new File(folder('queue'), id));
    db.runSync('INSERT INTO upload (id, file) VALUES (?, ?)', id, asset.fileName ?? 'photo');
    tell(`Kept a copy of ${asset.fileName ?? 'a photo'}`);
  }
  void runQueue();
}

export async function runQueue() {
  if (running || !store.get('refreshToken')) return;
  running = true;
  try {
    for (;;) {
      const next = db.getFirstSync<{ id: string; file: string }>("SELECT id, file FROM upload WHERE state = 'waiting' LIMIT 1");
      if (!next) break;
      const file = new File(folder('queue'), next.id);
      const token = await freshToken();
      const answer = await file.upload(`${serverUrl()}/api/photos`, {
        uploadType: UploadType.MULTIPART,
        fieldName: 'file',
        parameters: { uploadId: next.id },
        headers: { Authorization: `Bearer ${token}` },
      });
      if (answer.status === 401 || answer.status >= 500) throw new Error(`The server answered ${answer.status}`);
      const ok = answer.status === 200;
      db.runSync('UPDATE upload SET state = ?, note = ? WHERE id = ?', ok ? 'done' : 'failed', answer.body, next.id);
      if (ok) file.delete();
      tell(ok ? `${next.file}: ${JSON.parse(answer.body).outcome}` : `${next.file}: ${answer.body}`);
    }
  } catch (error) {
    tell(`Paused: ${error instanceof Error ? error.message : error}`);
  } finally {
    running = false;
  }
}
AppState.addEventListener('change', (state) => { if (state === 'active') void runQueue(); });

export async function saveOffline(photos: Photo[], progress: (done: number) => void) {
  const saved = folder('saved');
  let done = 0;
  for (const photo of photos) {
    const target = new File(saved, `${photo.id}.jpg`);
    if (!target.exists) {
      await File.downloadFileAsync(`${serverUrl()}/api/photos/${photo.id}?small=true`, target, {
        headers: { Authorization: `Bearer ${await freshToken()}` },
      });
    }
    progress(++done);
  }
  store.set('savedPhotos', JSON.stringify(photos));
}
export const savedPhotos = (): Photo[] => JSON.parse(store.get('savedPhotos') ?? '[]');
export const savedUri = (id: string) => new File(folder('saved'), `${id}.jpg`).uri;
export const onDrop = (_: () => void) => () => {};
