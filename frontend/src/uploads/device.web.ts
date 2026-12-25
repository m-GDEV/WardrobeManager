import { server } from '@/server/session';
import type { Place, Upload } from './queue';

// A browser can't keep the photos after the page closes, so it warns before closing instead.
const files = new Map<string, File>();
window.addEventListener('beforeunload', (event) => { if (files.size > 0) event.preventDefault(); });

export const place: Place = {
  read: () => [],
  write: () => {},
  send: (upload) => server.upload(`/api/uploads/${upload.id}`, (url, headers) => fetch(url, {
    method: 'PUT',
    body: files.get(upload.id),
    headers: { ...headers, 'Content-Type': 'application/octet-stream' },
    credentials: 'include',
  })),
  discard: (upload) => { files.delete(upload.id); },
};

// crypto.randomUUID only exists on https pages, and a home server may use http.
function uuid() {
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6]! & 0x0f) | 0x40;
  bytes[8] = (bytes[8]! & 0x3f) | 0x80;
  return Array.from(bytes, (byte, i) => ([4, 6, 8, 10].includes(i) ? '-' : '') + byte.toString(16).padStart(2, '0')).join('');
}

const keep = (chosen: Iterable<File>): Upload[] => Array.from(chosen, (file) => {
  const id = uuid();
  files.set(id, file);
  return { id, name: file.name, server: server.address() };
});

export const choosePhotos = () => new Promise<Upload[]>((resolve) => {
  const input = document.createElement('input');
  input.type = 'file';
  input.accept = 'image/*,.heic,.heif';
  input.multiple = true;
  input.onchange = () => resolve(keep(input.files ?? []));
  input.oncancel = () => resolve([]);
  input.click();
});

export const takePhoto: (() => Promise<Upload[]>) | undefined = undefined;

export function onReturn(action: () => void) {
  window.addEventListener('online', action);
  return () => window.removeEventListener('online', action);
}

export function onDrop(action: (uploads: Upload[]) => void) {
  const over = (event: DragEvent) => event.preventDefault();
  const drop = (event: DragEvent) => {
    event.preventDefault();
    if (event.dataTransfer?.files.length) action(keep(event.dataTransfer.files));
  };
  window.addEventListener('dragover', over);
  window.addEventListener('drop', drop);
  return () => {
    window.removeEventListener('dragover', over);
    window.removeEventListener('drop', drop);
  };
}
