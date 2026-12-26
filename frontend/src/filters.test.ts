import { expect, it } from 'vitest';
import { cleanFilters, filterItems, groupItems, isFiltering, noFilters, type Filters } from './filters';
import type { AllLists, ItemSummary } from './server/api/types.gen';

const category = (id: string, group: 'top' | 'shoe', name: string) => ({ id, group, name, isDefaultForGroup: false, itemCount: 0 });
const lists: AllLists = {
  categories: [category('shirt', 'top', 'Shirt'), category('tee', 'top', 'T-shirt'), category('boots', 'shoe', 'Boots')],
  colours: [{ id: 'navy', name: 'Navy', hex: '#000080', itemCount: 0 }, { id: 'red', name: 'Red', hex: '#ff0000', itemCount: 0 }],
  seasons: [{ id: 'summer', name: 'Summer', itemCount: 0 }, { id: 'winter', name: 'Winter', itemCount: 0 }], sizes: [],
};
const item = (id: string, details: Partial<ItemSummary>): ItemSummary => ({
  id, photoId: id, width: 1, height: 1, createdAt: '', name: null, categoryId: null, size: null, colourIds: [], seasonIds: [],
  isFavourite: false, deletedAt: null, needsReview: false, background: 'notRequested', ...details,
});
// Newest first, the way the server sends them.
const items = [
  item('boots', { categoryId: 'boots', name: 'Hiking', colourIds: ['red'], seasonIds: ['winter'] }),
  item('tee', { categoryId: 'tee', name: 'Été', colourIds: ['navy', 'red'], seasonIds: ['summer'], isFavourite: true }),
  item('shirt', { categoryId: 'shirt', colourIds: ['navy'], size: 'M' }),
  item('new', {}),
];
const find = (filters: Partial<Filters>) => filterItems(items, lists, { ...noFilters, ...filters }).map(({ id }) => id);

it.each<[string, Partial<Filters>, string[]]>([
  ['nothing', {}, ['boots', 'tee', 'shirt', 'new']],
  ['a group', { group: 'top' }, ['tee', 'shirt']],
  ['a type', { categoryIds: ['tee', 'boots'] }, ['boots', 'tee']],
  ['any of the colours', { colourIds: ['navy'] }, ['tee', 'shirt']],
  ['a season, and clothes without one', { seasonIds: ['winter'] }, ['boots', 'shirt', 'new']],
  ['only marked seasons', { seasonIds: ['winter'], onlyMarkedSeasons: true }, ['boots']],
  ['favourites', { onlyFavourites: true }, ['tee']],
  ['several kinds together', { group: 'top', colourIds: ['red'], seasonIds: ['summer'] }, ['tee']],
  ['text without its accents', { text: ' ete ' }, ['tee']],
  ['words from different details', { text: 'navy m' }, ['shirt']],
  ['part of a type', { text: 'SHIRT' }, ['tee', 'shirt']],
])('filters by %s', (_, filters, expected) => expect(find(filters)).toEqual(expected));

it('sorts, and puts clothes without a name or type last', () => {
  expect(find({ sort: 'oldest' })).toEqual(['new', 'shirt', 'tee', 'boots']);
  expect(find({ sort: 'name' })).toEqual(['tee', 'boots', 'shirt', 'new']);
  expect(find({ sort: 'type' })).toEqual(['shirt', 'tee', 'boots', 'new']);
  expect(groupItems(items, lists).map((part) => [part.group, part.items.length])).toEqual([['top', 2], ['shoe', 1], [undefined, 1]]);
});

it('forgets saved filters that no longer exist, and never keeps the search', () => {
  const saved = { text: 'boots', colourIds: ['navy', 'gone'], sort: 'size', group: 'cape' } as unknown as Filters;
  expect(cleanFilters(saved, lists)).toEqual({ ...noFilters, colourIds: ['navy'] });
  expect(isFiltering(noFilters)).toBe(false);
  expect(isFiltering({ ...noFilters, sort: 'name' })).toBe(false);
});
