import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { NoConnection, ServerError } from '../server/client';
import { createQueue, type Upload } from './queue';

let saved: Upload[];
let sent: string[];
let discarded: string[];
let send: (upload: Upload) => Promise<void>;

const photo = (id: string, server = 'home'): Upload => ({ id, name: `${id}.jpg`, server });
const queue = () => createQueue({
  read: () => saved,
  write: (uploads) => { saved = uploads; },
  send: async (upload) => { sent.push(upload.id); await send(upload); return new Response(); },
  discard: (upload) => { discarded.push(upload.id); },
}, () => 'home');

beforeEach(() => {
  vi.useFakeTimers();
  [saved, sent, discarded] = [[], [], []];
  send = async () => {};
});
afterEach(() => { vi.useRealTimers(); });

it('sends photos one after the other and then forgets them', async () => {
  let busy = 0;
  send = async () => {
    expect(++busy).toBe(1);
    await Promise.resolve();
    busy--;
  };
  const uploads = queue();

  uploads.add([photo('a'), photo('b')]);
  uploads.add([photo('c')]);
  await vi.advanceTimersByTimeAsync(0);

  expect(sent).toEqual(['a', 'b', 'c']);
  expect(discarded).toEqual(['a', 'b', 'c']);
  expect(saved).toEqual([]);
  expect(uploads.read()).toMatchObject({ added: 3, pause: '', sending: undefined });
});

it('continues with the same id after the app was closed', async () => {
  send = () => new Promise(() => {});
  queue().add([photo('a'), photo('b')]);
  await vi.advanceTimersByTimeAsync(0);

  send = async () => {};
  await queue().run();

  expect(sent).toEqual(['a', 'a', 'b']);
  expect(saved).toEqual([]);
});

it.each([new NoConnection(), new ServerError(502, 'Bad gateway'), new ServerError(401, 'Log in')])('keeps the photo and tries again later after: %s', async (error) => {
  send = async () => { throw error; };
  const uploads = queue();
  uploads.add([photo('a'), photo('b')]);
  await vi.advanceTimersByTimeAsync(0);

  expect(sent).toEqual(['a']);
  expect(saved).toHaveLength(2);
  expect(uploads.read().pause).toBe(error.message);

  send = async () => {};
  await vi.advanceTimersByTimeAsync(30_000);
  expect(saved).toEqual([]);
  expect(uploads.read().pause).toBe('');
});

it('says why a photo was refused, and goes on with the next one', async () => {
  send = async ({ id }) => { if (id === 'a') throw new ServerError(400, 'This is not a photo.'); };
  const uploads = queue();
  uploads.add([photo('a'), photo('b')]);
  await vi.advanceTimersByTimeAsync(0);

  expect(sent).toEqual(['a', 'b']);
  expect(saved).toEqual([{ ...photo('a'), problem: 'This is not a photo.', isDuplicate: false }]);

  uploads.remove(saved[0]!);
  expect(saved).toEqual([]);
  expect(discarded).toEqual(['b', 'a']);
});

it('never sends a photo to another server', async () => {
  const uploads = queue();
  uploads.add([photo('a', 'work'), photo('b')]);
  await vi.advanceTimersByTimeAsync(0);

  expect(sent).toEqual(['b']);
  expect(saved).toEqual([photo('a', 'work')]);
});

it('asks before adding a photo that is already in the closet', async () => {
  const allowed: (boolean | undefined)[] = [];
  send = async ({ allowDuplicate }) => {
    allowed.push(allowDuplicate);
    if (!allowDuplicate) throw new ServerError(409, 'This photo is already in your closet.');
  };
  const uploads = queue();
  uploads.add([photo('a')]);
  await vi.advanceTimersByTimeAsync(0);
  expect(saved[0]).toMatchObject({ id: 'a', isDuplicate: true });

  uploads.addAnyway(saved[0]!);
  await vi.advanceTimersByTimeAsync(0);
  expect(allowed).toEqual([undefined, true]);
  expect(saved).toEqual([]);
});
