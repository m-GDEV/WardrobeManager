import { expect, it } from 'vitest';
import { newRow, type Row } from './outfits';
import type { AllLists, ClothingGroup, ItemSummary } from './server/api/types.gen';
import { canShuffle, shuffleNew, shuffleRows, type Wardrobe } from './shuffle';

const kinds: ClothingGroup[] = ['top', 'bottom', 'onePiece', 'shoe', 'sportswear'];
const lists: AllLists = { categories: kinds.map((group) => ({ id: group, group, name: group, isDefaultForGroup: false, itemCount: 0 })), colours: [], seasons: [], sizes: [], };
const item = (id: string, categoryId: ClothingGroup): ItemSummary => ({
  id, photoId: id, width: 1, height: 1, createdAt: '', name: null, categoryId, size: null, colourIds: [], seasonIds: [],
  isFavourite: false, deletedAt: null, needsReview: false, background: 'notRequested',
});
const several = (kind: ClothingGroup, count: number) => Array.from({ length: count }, (_, i) => item(`${kind}${i + 1}`, kind));
const closet = [...several('top', 5), ...several('bottom', 5), ...several('shoe', 3), ...several('sportswear', 3)];

/** Always the same numbers, so a test never fails by chance. */
function dice(seed = 1) {
  let state = seed;
  return () => { state = (state * 48271) % 2147483647; return state / 2147483647; };
}
const wardrobe = (some: Partial<Wardrobe> = {}): Wardrobe => ({ closet, found: some.closet ?? closet, lists, together: [], random: dice(), ...some });
const ids = ({ rows }: { rows: Row[] }) => rows.map(({ itemId }) => itemId);
const times = <T>(count: number, action: () => T) => Array.from({ length: count }, action);

it('always has a top, a bottom and shoes, and never sportswear', () => {
  const all = wardrobe();
  for (const outfit of times(200, () => shuffleNew(all))) expect(outfit.rows.map(({ kind }) => kind)).toEqual(['top', 'bottom', 'shoe']);
});

it('picks a one-piece as often as there are', () => {
  const all = wardrobe({ closet: [...closet, ...several('onePiece', 5)] });
  const count = times(1000, () => shuffleNew(all)).filter(({ rows }) => rows[0]!.kind === 'onePiece').length;
  expect(count).toBeGreaterThan(400);
  expect(count).toBeLessThan(600);
  expect(canShuffle(wardrobe({ closet: several('onePiece', 1) }))).toBe(true);
  expect(canShuffle(wardrobe({ closet: several('top', 3) }))).toBe(false);
});

it('keeps locked rows, and changes all others', () => {
  const all = wardrobe();
  const rows = [newRow('top', 'top1'), newRow('bottom', 'bottom1'), newRow('sportswear', 'sportswear1')];
  for (const [top, bottom, sport] of times(50, () => ids(shuffleRows(rows, [rows[0]!.key], all)))) {
    expect(top).toBe('top1');
    expect(bottom).not.toBe('bottom1');
    expect(sport).toBe('sportswear1');
  }
});

it('adds a missing bottom, and never picks one item twice', () => {
  const rows = [newRow('top', 'top1'), newRow('top', 'top2')];
  const all = wardrobe({ closet: [...several('top', 3), ...several('bottom', 1)] });
  for (const outfit of times(50, () => shuffleRows(rows, [], all))) {
    expect(outfit.rows.map(({ kind }) => kind)).toEqual(['top', 'top', 'bottom']);
    expect(new Set(ids(outfit)).size).toBe(3);
  }
});

it('picks something else and says so when nothing fits the filters', () => {
  const found = [...several('top', 1), ...several('bottom', 5)];
  const { rows, misses } = shuffleNew(wardrobe({ found }));
  expect(rows[0]!.itemId).toBe('top1');
  expect(rows).toHaveLength(3);
  expect(misses).toEqual(['shoe']);
});

it('picks clothes that go well together much more often, but not always', () => {
  const all = wardrobe({ together: [['top1', 'bottom1']] });
  const rows = [newRow('top', 'top1'), newRow('bottom', '')];
  const count = times(1000, () => ids(shuffleRows(rows, [rows[0]!.key], all))).filter(([, bottom]) => bottom === 'bottom1').length;
  expect(count).toBeGreaterThan(700);
  expect(count).toBeLessThan(900);
});

it('avoids some items as long as there are others', () => {
  const all = wardrobe({ closet: [...several('top', 3), ...several('bottom', 1)] });
  for (const outfit of times(50, () => shuffleNew(all, ['top1', 'top2', 'bottom1']))) expect(ids(outfit)).toEqual(['top3', 'bottom1']);
});
