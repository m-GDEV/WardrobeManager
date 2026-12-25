import { groups } from './lists';
import type { AllLists, ClothingGroup, ItemSummary } from './server/api/types.gen';

export const sorts = ['newest', 'oldest', 'name', 'type'] as const;
export type Sort = (typeof sorts)[number];

export type Filters = {
  text: string;
  group?: ClothingGroup;
  categoryIds: string[];
  colourIds: string[];
  seasonIds: string[];
  /** Leaves out clothes without a season. Otherwise they fit every season. */
  onlyMarkedSeasons: boolean;
  onlyFavourites: boolean;
  sort: Sort;
};

export const noFilters: Filters = { text: '', categoryIds: [], colourIds: [], seasonIds: [], onlyMarkedSeasons: false, onlyFavourites: false, sort: 'newest' };

export const isFiltering = ({ text, group, categoryIds, colourIds, seasonIds, onlyFavourites }: Filters) =>
  !!text.trim() || !!group || onlyFavourites || [categoryIds, colourIds, seasonIds].some((ids) => ids.length > 0);

const plain = (text: string) => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
const overlaps = (some: string[], others: string[]) => some.some((id) => others.includes(id));

/** Within one kind of filter, any choice is enough. Different kinds all have to fit. */
export function filterItems(items: ItemSummary[], lists: AllLists, filters: Filters): ItemSummary[] {
  const categories = new Map(lists.categories.map((category) => [category.id, category]));
  const colours = new Map(lists.colours.map((colour) => [colour.id, colour.name]));
  const words = plain(filters.text).split(/\s+/).filter(Boolean);

  const found = items.filter((item) => {
    const category = item.categoryId ? categories.get(item.categoryId) : undefined;
    if (filters.group && category?.group !== filters.group) return false;
    if (filters.categoryIds.length > 0 && !(item.categoryId && filters.categoryIds.includes(item.categoryId))) return false;
    if (filters.colourIds.length > 0 && !overlaps(item.colourIds, filters.colourIds)) return false;
    if (filters.seasonIds.length > 0 && !overlaps(item.seasonIds, filters.seasonIds) && (item.seasonIds.length > 0 || filters.onlyMarkedSeasons)) return false;
    if (filters.onlyFavourites && !item.isFavourite) return false;
    if (words.length === 0) return true;
    const text = plain([item.name, category?.name, item.size, ...item.colourIds.map((id) => colours.get(id))].filter(Boolean).join(' '));
    return words.every((word) => text.includes(word));
  });

  // The server sends the newest first.
  if (filters.sort === 'oldest') return found.reverse();
  if (filters.sort === 'name') return found.sort((a, b) => (!a.name || !b.name ? Number(!a.name) - Number(!b.name) : a.name.localeCompare(b.name)));
  if (filters.sort === 'type') {
    const order = new Map(lists.categories.map(({ id }, i) => [id, i]));
    const place = (item: ItemSummary) => (item.categoryId ? order.get(item.categoryId) : undefined) ?? Infinity;
    return found.sort((a, b) => (place(a) === place(b) ? 0 : place(a) - place(b)));
  }
  return found;
}

/** Clothes from head to toe. Those without a type come last. */
export function groupItems(items: ItemSummary[], lists: AllLists): { group?: ClothingGroup; items: ItemSummary[] }[] {
  const groupOf = new Map(lists.categories.map(({ id, group }) => [id, group]));
  return [...groups, undefined]
    .map((group) => ({ group, items: items.filter((item) => (item.categoryId ? groupOf.get(item.categoryId) : undefined) === group) }))
    .filter((part) => part.items.length > 0);
}

/** Only what can still be found: a deleted colour in a saved filter would hide everything. */
export function cleanFilters(saved: Partial<Filters>, lists: AllLists): Filters {
  const known = (ids: string[] | undefined, entries: { id: string }[]) => (ids ?? []).filter((id) => entries.some((entry) => entry.id === id));
  return {
    ...noFilters,
    group: groups.find((group) => group === saved.group),
    categoryIds: known(saved.categoryIds, lists.categories),
    colourIds: known(saved.colourIds, lists.colours),
    seasonIds: known(saved.seasonIds, lists.seasons),
    onlyMarkedSeasons: saved.onlyMarkedSeasons === true,
    onlyFavourites: saved.onlyFavourites === true,
    sort: sorts.find((sort) => sort === saved.sort) ?? 'newest',
  };
}

/** The rows of an outfit already decide the kind, and have their own order. */
export const forOutfit = (filters: Filters): Filters => ({ ...filters, group: undefined, categoryIds: [], sort: 'newest' });

/** The filters in words, such as "Navy, Winter, favourites". */
export function describeFilters(filters: Filters, lists: AllLists): string {
  const names = (ids: string[], entries: { id: string; name: string }[]) => entries.filter(({ id }) => ids.includes(id)).map(({ name }) => name);
  return [
    ...(filters.text.trim() ? [`"${filters.text.trim()}"`] : []),
    ...names(filters.colourIds, lists.colours),
    ...names(filters.seasonIds, lists.seasons),
    ...(filters.onlyFavourites ? ['favourites'] : []),
  ].join(', ');
}
