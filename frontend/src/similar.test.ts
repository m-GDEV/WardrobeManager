import { expect, it } from 'vitest';
import type { AllLists, ItemSummary } from './server/api/types.gen';
import { similarItems, similarText } from './similar';

const lists: AllLists = {
  categories: [{ id: 'tee', group: 'top', name: 'T-shirt', isDefaultForGroup: false, itemCount: 0 }, { id: 'top', group: 'top', name: 'Top (unspecified)', isDefaultForGroup: true, itemCount: 0 }],
  colours: [{ id: 'navy', name: 'Navy', hex: '#000080', itemCount: 0 }, { id: 'red', name: 'Red', hex: '#ff0000', itemCount: 0 }],
  seasons: [], sizes: [],
};
const item = (id: string, categoryId: string | null, ...colourIds: string[]): ItemSummary => ({
  id, photoId: id, width: 1, height: 1, createdAt: '', name: null, categoryId, size: null, colourIds, seasonIds: [],
  isFavourite: false, deletedAt: null, needsReview: false, background: 'notRequested',
});
const closet = [item('a', 'tee', 'red'), item('b', 'tee', 'navy'), item('c', 'top', 'navy'), item('d', 'tee')];

it('finds the same type, with shared colours first', () => {
  expect(similarItems({ categoryId: 'tee', colourIds: ['navy'] }, closet)).toMatchObject({ items: [{ id: 'b' }, { id: 'a' }, { id: 'd' }], sameColour: 1 });
  expect(similarItems({ categoryId: null, colourIds: ['navy'] }, closet).items).toEqual([]);
});

it.each([
  ['tee', ['navy'], 'You already own 3 like this (T-shirt). 1 in Navy.'],
  ['tee', [], 'You already own 3 like this (T-shirt).'],
  ['top', ['red'], 'You already own 1 like this (Tops). None in Red.'],
  [null, ['red'], ''],
])('says how many similar clothes there are: %s %s', (categoryId, colourIds, text) => expect(similarText({ categoryId, colourIds }, closet, lists)).toBe(text));

it('says so when there is nothing similar', () => expect(similarText({ categoryId: 'tee', colourIds: [] }, [], lists)).toBe("You don't own anything like this yet (T-shirt)."));
