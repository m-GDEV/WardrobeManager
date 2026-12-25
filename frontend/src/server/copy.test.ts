import { expect, it } from 'vitest';
import type { ItemDetails, ItemSummary, OutfitDetails, PlanDetails } from './api/types.gen';
import { answerFrom, makeCopy, photosOf, readCopy } from './copy';

const item = (id: string, some: Partial<ItemSummary> = {}) => ({ id, photoId: `photo-${id}`, background: 'notRequested', ...some }) as ItemSummary;
const answers: Record<string, unknown> = {
  '/api/me': { name: 'Sam' },
  '/api/lists': { categories: [] },
  '/api/items': [item('shirt', { background: 'done' }), item('jeans')],
  '/api/items/details?today=2026-12-25': [{ id: 'shirt', notes: 'Warm' }] as ItemDetails[],
  '/api/outfits': [{ id: 'friday', items: [item('jeans'), item('old')] }] as OutfitDetails[],
  '/api/combinations': [],
  '/api/plans?from=2026-11-06&to=2027-02-12': [{ id: 'a', date: '2026-12-25', items: [] }, { id: 'b', date: '2026-12-26', items: [] }] as unknown as PlanDetails[],
};
const make = () => makeCopy(async <T>(path: string) => {
  if (!(path in answers)) throw new Error(path);
  return answers[path] as T;
}, '2026-12-25');

it('gives the same answers as the server', async () => {
  const copy = readCopy(JSON.stringify(await make()))!;
  for (const path of ['/api/me', '/api/lists', '/api/items', '/api/outfits', '/api/combinations']) expect(answerFrom(copy, path)).toEqual(answers[path]);
  expect(answerFrom(copy, '/api/items/shirt?today=2026-12-26')).toMatchObject({ notes: 'Warm' });
  expect(answerFrom(copy, '/api/outfits/friday')).toMatchObject({ id: 'friday' });
  expect(answerFrom(copy, '/api/plans/b')).toMatchObject({ id: 'b' });
  expect(answerFrom(copy, '/api/plans?from=2026-12-26&to=2026-12-27')).toMatchObject([{ id: 'b' }]);
});

it('says nothing about what it does not have', async () => {
  const copy = await make();
  for (const path of ['/api/items/deleted', '/api/items/considering', '/api/items/gone', '/api/photos/x/colours', '/api/plans?from=2027-02-10&to=2027-02-16']) expect(answerFrom(copy, path)).toBeUndefined();
});

it('needs each photo once, also of deleted clothes in an outfit', async () =>
  expect(photosOf(await make())).toEqual([{ id: 'photo-shirt', version: 'small-cutout' }, { id: 'photo-jeans', version: 'small' }, { id: 'photo-old', version: 'small' }]));

it('ignores a copy from another version, or a broken one', async () => {
  const copy = await make();
  expect(readCopy(JSON.stringify({ ...copy, version: copy.version - 1 }))).toBeUndefined();
  expect(readCopy('{')).toBeUndefined();
  expect(readCopy(null)).toBeUndefined();
});
