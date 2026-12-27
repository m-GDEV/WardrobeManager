import { expect, it } from 'vitest';
import { addRow, arrange, newRows, optionsFor, rowsOf, sortItems, type Row } from './outfits';
import type { AllLists, ClothingGroup, ItemSummary } from './server/api/types.gen';

const kinds: ClothingGroup[] = ['top', 'bottom', 'onePiece', 'shoe'];
const lists: AllLists = { categories: kinds.map((group) => ({ id: group, group, name: group, isDefaultForGroup: false, itemCount: 0 })), colours: [], seasons: [], sizes: [], };
const item = (id: string, categoryId: string | null): ItemSummary => ({
  id, photoId: id, width: 1, height: 1, createdAt: '', name: null, categoryId, size: null, colourIds: [], seasonIds: [],
  isFavourite: false, deletedAt: null, needsReview: false, background: 'notRequested',
});
const closet = [item('boots', 'shoe'), item('tee', 'top'), item('sweater', 'top'), item('jeans', 'bottom'), item('dress', 'onePiece'), item('thing', null)];
const [boots, tee, sweater, jeans, dress, thing] = closet as [ItemSummary, ItemSummary, ItemSummary, ItemSummary, ItemSummary, ItemSummary];
const ids = (rows: Row[]) => rows.map(({ itemId }) => itemId);

it('starts from head to toe, with what the closet has', () => {
  expect(ids(newRows(closet, lists))).toEqual(['tee', 'jeans', 'boots']);
  expect(ids(newRows([boots, tee], lists))).toEqual(['tee', 'boots']);
  expect(newRows([], lists)).toEqual([]);
});

it('starts around one item', () => {
  expect(ids(newRows(closet, lists, sweater))).toEqual(['sweater', 'jeans', 'boots']);
  expect(ids(newRows(closet, lists, dress))).toEqual(['dress', 'boots']);
  expect(ids(newRows(closet, lists, thing))).toEqual(['tee', 'jeans', 'boots', 'thing']);
});

it('has room for layers, but never for the same item twice', () => {
  const layers = addRow(newRows(closet, lists), 'top', closet, lists);
  expect(ids(layers)).toEqual(['tee', 'sweater', 'jeans', 'boots']);
  expect(addRow(layers, 'top', closet, lists)).toBe(layers);
  expect(optionsFor(layers[0]!, layers, closet, closet, lists)).toEqual([tee]);
});

it('puts a one-piece in place of tops and bottoms, and allows a top under it', () => {
  const rows = addRow(newRows(closet, lists), 'onePiece', closet, lists);
  expect(ids(rows)).toEqual(['dress', 'boots']);
  expect(ids(addRow(rows, 'top', closet, lists))).toEqual(['tee', 'dress', 'boots']);
});

it('keeps the chosen item, even when it was deleted or does not fit the filters', () => {
  const gone = { ...item('old', 'top'), deletedAt: '2026-12-01' };
  const rows = rowsOf([gone, jeans], lists);
  expect(optionsFor(rows[0]!, rows, [sweater], [gone, ...closet], lists)).toEqual([gone, sweater]);
  expect(optionsFor(rows[1]!, rows, [sweater], [gone, ...closet], lists)).toEqual([jeans]);
});

it('arranges photos of any number of items', () => {
  expect(sortItems([thing, boots, tee], lists)).toEqual([tee, boots, thing]);
  expect([1, 2, 3, 4, 5, 6, 7, 9, 12].map(arrange)).toEqual([[1], [1, 1], [2, 1], [2, 2], [2, 3], [3, 3], [3, 3, 1], [3, 3, 3], [3, 3, 3]]);
});
