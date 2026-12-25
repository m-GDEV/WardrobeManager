import { groups, groupNames } from './lists';
import type { AllLists, ClothingGroup, ItemSummary } from './server/api/types.gen';

/** A kind of clothing. Clothes without a type can be worn too. */
export type Kind = ClothingGroup | 'none';
export const kinds: Kind[] = [...groups, 'none'];
export const kindName = (kind: Kind) => (kind === 'none' ? 'No type yet' : groupNames[kind]);

/** One row in the outfit builder. The user swipes through a kind of clothing, and one item is chosen. */
export type Row = { key: string; kind: Kind; itemId: string };

export const MAX_ROWS = 30;

let lastKey = 0;
export const newRow = (kind: Kind, itemId: string): Row => ({ key: String(++lastKey), kind, itemId });

export function kindFinder(lists: AllLists) {
  const groupOf = new Map(lists.categories.map(({ id, group }) => [id, group]));
  return (item: Pick<ItemSummary, 'categoryId'>): Kind => (item.categoryId && groupOf.get(item.categoryId)) || 'none';
}

export const sortRows = (rows: Row[]) => [...rows].sort((a, b) => kinds.indexOf(a.kind) - kinds.indexOf(b.kind));

export function sortItems(items: ItemSummary[], lists: AllLists) {
  const kindOf = kindFinder(lists);
  return [...items].sort((a, b) => kinds.indexOf(kindOf(a)) - kinds.indexOf(kindOf(b)));
}

export const rowsOf = (items: Pick<ItemSummary, 'id' | 'categoryId'>[], lists: AllLists) => {
  const kindOf = kindFinder(lists);
  return sortRows(items.map((item) => newRow(kindOf(item), item.id)));
};

/** A new outfit starts with a top, a bottom and shoes, or a one-piece and shoes. */
export function newRows(closet: ItemSummary[], lists: AllLists, first?: Pick<ItemSummary, 'id' | 'categoryId'>): Row[] {
  const kindOf = kindFinder(lists);
  const firstKind = first && kindOf(first);
  const body: Kind[] = firstKind === 'onePiece' ? ['shoe'] : ['top', 'bottom', 'shoe'];
  const rows = first ? rowsOf([first], lists) : [];
  return body.filter((kind) => kind !== firstKind).reduce((all, kind) => addRow(all, kind, closet, lists), rows);
}

/** Adds the first item that isn't in the outfit yet. A one-piece takes the place of tops and bottoms. */
export function addRow(rows: Row[], kind: Kind, closet: ItemSummary[], lists: AllLists): Row[] {
  const kindOf = kindFinder(lists);
  const item = closet.find((other) => kindOf(other) === kind && !rows.some(({ itemId }) => itemId === other.id));
  if (!item) return rows;
  const kept = kind === 'onePiece' ? rows.filter((other) => other.kind !== 'top' && other.kind !== 'bottom') : rows;
  return sortRows([...kept, newRow(kind, item.id)]);
}

/** What the user can swipe to. The chosen item is always there, even when the filters leave it out or it was deleted. */
export function optionsFor({ key, kind, itemId }: Row, rows: Row[], found: ItemSummary[], known: ItemSummary[], lists: AllLists) {
  const kindOf = kindFinder(lists);
  const taken = new Set(rows.filter((other) => other.key !== key).map((other) => other.itemId));
  const options = found.filter((item) => kindOf(item) === kind && !taken.has(item.id));
  if (options.some(({ id }) => id === itemId)) return options;
  const chosen = known.find(({ id }) => id === itemId);
  return chosen ? [chosen, ...options] : options;
}

/** How many photos go next to each other in the picture of an outfit, from top to bottom. */
export function arrange(count: number): number[] {
  const shown = Math.min(count, 9);
  if (shown <= 2) return Array.from({ length: shown }, () => 1);
  if (shown <= 4) return [2, shown - 2];
  return shown <= 6 ? [shown - 3, 3] : [3, 3, shown - 6];
}
