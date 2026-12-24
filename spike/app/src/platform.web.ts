import { serverUrl, type Photo } from './api';

export type QueueCount = { waiting: number; done: number; failed: number; note: string };

export const isWeb = true;
export const store = {
  get: (key: string) => localStorage.getItem(key),
  set: (key: string, value: string) => localStorage.setItem(key, value),
  remove: (key: string) => localStorage.removeItem(key),
};

const waiting: { id: string; file: File }[] = [];
const count: QueueCount = { waiting: 0, done: 0, failed: 0, note: '' };
let listener: ((count: QueueCount) => void) | undefined;
let running = false;

const tell = (note: string) => { count.note = note; count.waiting = waiting.length; listener?.({ ...count }); };
export const countQueue = () => ({ ...count });
export function onQueue(next: (count: QueueCount) => void) {
  listener = next;
  next(countQueue());
  return () => { listener = undefined; };
}

// crypto.randomUUID only exists on https pages, and a home server may use http.
const uuid = () => {
  const b = crypto.getRandomValues(new Uint8Array(16));
  b[6] = (b[6]! & 0x0f) | 0x40;
  b[8] = (b[8]! & 0x3f) | 0x80;
  return Array.from(b, (x, i) => ([4, 6, 8, 10].includes(i) ? '-' : '') + x.toString(16).padStart(2, '0')).join('');
};

function add(files: Iterable<File>) {
  for (const file of files) waiting.push({ id: uuid(), file });
  void runQueue();
}

export async function pickPhotos() {
  const input = document.createElement('input');
  input.type = 'file';
  input.accept = 'image/*,.heic';
  input.multiple = true;
  input.onchange = () => add(input.files ?? []);
  input.click();
}

export async function runQueue() {
  if (running) return;
  running = true;
  try {
    while (waiting[0]) {
      const { id, file } = waiting[0];
      tell(`Uploading ${file.name}`);
      const body = new FormData();
      body.append('file', file);
      body.append('uploadId', id);
      const answer = await fetch(`${serverUrl()}/api/photos`, { method: 'POST', body });
      if (answer.status === 401 || answer.status >= 500) throw new Error(`The server answered ${answer.status}`);
      waiting.shift();
      if (answer.ok) { count.done++; tell(`${file.name}: ${(await answer.json()).outcome}`); }
      else { count.failed++; tell(`${file.name}: ${await answer.text()}`); }
    }
  } catch (error) {
    tell(`Paused: ${error instanceof Error ? error.message : error}`);
  } finally {
    running = false;
  }
}
window.addEventListener('beforeunload', (event) => { if (waiting.length) event.preventDefault(); });

export function onDrop(dropped: () => void) {
  const over = (event: DragEvent) => event.preventDefault();
  const drop = (event: DragEvent) => {
    event.preventDefault();
    if (event.dataTransfer?.files.length) { add(event.dataTransfer.files); dropped(); }
  };
  window.addEventListener('dragover', over);
  window.addEventListener('drop', drop);
  return () => { window.removeEventListener('dragover', over); window.removeEventListener('drop', drop); };
}

export async function saveOffline(_: Photo[], __: (done: number) => void) {}
export const savedPhotos = (): Photo[] => [];
export const savedUri = (_: string) => '';
