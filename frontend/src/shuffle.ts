import { sortRows, kindFinder, newRow, type Kind, type Row } from './outfits';
import type { AllLists, ItemSummary } from './server/api/types.gen';

/** Nobody goes out in these by chance. The user can still add them. */
const NEVER: Kind[] = ['sleepAndSwim', 'sportswear'];
/** How often clothes that go well together are picked together, when there are any. It stays below 1 so that other outfits still happen. */
const TOGETHER = 0.75;

export type Wardrobe = {
  closet: ItemSummary[];
  /** The part of the closet that fits the filters. */
  found: ItemSummary[];
  lists: AllLists;
  /** Ids of items that go well together. */
  together: string[][];
  random?: () => number;
};

/** Misses are the kinds where nothing fits the filters, so the item is any of that kind. */
export type Shuffled = { rows: Row[]; misses: Kind[] };

/** An outfit has a top and a bottom, or a one-piece. */
export function canShuffle({ closet, lists }: Pick<Wardrobe, 'closet' | 'lists'>) {
  const has = new Set(closet.map(kindFinder(lists)));
  return has.has('onePiece') || (has.has('top') && has.has('bottom'));
}

/** A whole outfit by chance. It avoids some items when there are others, for example those of the day before. */
export function shuffleNew(wardrobe: Wardrobe, avoid: string[] = []): Shuffled {
  const { closet, found, lists, random = Math.random } = wardrobe;
  const kindOf = kindFinder(lists);
  const count = (kind: Kind, items: ItemSummary[]) => items.filter((item) => kindOf(item) === kind).length;
  // One-pieces come up as often as there are, compared to tops. Kinds without anything that fits only come up when nothing else is left.
  const from = count('onePiece', found) > 0 || (count('top', found) > 0 && count('bottom', found) > 0) ? found : closet;
  const onePieces = count('onePiece', from);
  const tops = count('bottom', from) > 0 ? count('top', from) : 0;
  const isOnePiece = onePieces > 0 && random() * (onePieces + tops) < onePieces;
  const kinds: Kind[] = isOnePiece ? ['onePiece', 'shoe'] : ['top', 'bottom', 'shoe'];
  return shuffleRows(kinds.filter((kind) => count(kind, closet) > 0).map((kind) => newRow(kind, '')), [], wardrobe, avoid);
}

/** Changes every row that isn't locked, and adds a top and a bottom when they're missing. */
export function shuffleRows(rows: Row[], locked: string[], { closet, found, lists, together, random = Math.random }: Wardrobe, avoid: string[] = []): Shuffled {
  const kindOf = kindFinder(lists);
  const fits = new Set(found.map(({ id }) => id));
  const missing = rows.some(({ kind }) => kind === 'onePiece') ? [] : (['top', 'bottom'] as const).filter((kind) => !rows.some((row) => row.kind === kind) && closet.some((item) => kindOf(item) === kind));
  const all = sortRows([...rows, ...missing.map((kind) => newRow(kind, ''))]);
  const isKept = (row: Row) => locked.includes(row.key) || NEVER.includes(row.kind);

  const picked = new Map(all.filter(isKept).map((row) => [row.key, row.itemId]));
  const misses: Kind[] = [];
  const oneOf = <T>(some: T[]) => some[Math.floor(random() * some.length)]!;

  // In any order, so a shirt can decide the shoes and shoes can decide the shirt.
  const open = all.filter((row) => !isKept(row));
  while (open.length > 0) {
    const row = open.splice(Math.floor(random() * open.length), 1)[0]!;
    const used = new Set(picked.values());
    const possible = closet.filter((item) => kindOf(item) === row.kind && !used.has(item.id)).map(({ id }) => id);
    if (possible.length === 0) {
      if (row.itemId && !used.has(row.itemId)) picked.set(row.key, row.itemId);
      continue;
    }
    const fitting = possible.filter((id) => fits.has(id));
    if (fitting.length === 0) misses.push(row.kind);
    const pool = fitting.length > 0 ? fitting : possible;
    // Something else than now, and nothing to avoid, as long as there is a choice.
    const others = pool.filter((id) => id !== row.itemId);
    const fresh = [others.filter((id) => !avoid.includes(id)), others, pool].find((some) => some.length > 0)!;
    const partners = fresh.filter((id) => together.some((group) => group.includes(id) && group.some((other) => used.has(other))));
    picked.set(row.key, partners.length > 0 && random() < TOGETHER ? oneOf(partners) : oneOf(fresh));
  }
  return { rows: all.filter(({ key }) => picked.has(key)).map((row) => ({ ...row, itemId: picked.get(row.key)! })), misses: [...new Set(misses)] };
}
