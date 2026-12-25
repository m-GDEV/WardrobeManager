import type { AllLists, ClothingGroup } from './server/api/types.gen';

export const listKinds = ['types', 'colours', 'seasons', 'sizes'] as const;
export type ListKind = (typeof listKinds)[number];

export const listTitles: Record<ListKind, string> = { types: 'Types', colours: 'Colours', seasons: 'Seasons', sizes: 'Sizes' };

/** In the order they show, from head to toe. */
export const groupNames: Record<ClothingGroup, string> = {
  hat: 'Hats',
  outerwear: 'Outerwear',
  top: 'Tops',
  bottom: 'Bottoms',
  onePiece: 'One-pieces',
  socksAndUnderwear: 'Socks and underwear',
  shoe: 'Shoes',
  bag: 'Bags',
  accessory: 'Accessories',
  sleepAndSwim: 'Sleep and swim',
  sportswear: 'Sportswear',
};
export const groups = Object.keys(groupNames) as ClothingGroup[];

export type Entry = { id: string; name: string; itemCount: number; hex?: string; group?: ClothingGroup; isDefaultForGroup?: boolean };

export const entriesOf = (lists: AllLists, kind: ListKind): Entry[] => (kind === 'types' ? lists.categories : lists[kind]);

/** The address on the server. What the app calls a type is a category there. */
export const pathOf = (kind: ListKind) => (kind === 'types' ? '/api/categories' : `/api/${kind}`);

export const countItems = (count: number) => (count === 1 ? '1 item' : `${count} items`);

/** The entries an item has, in the order of the list. */
export const chosenIn = <T extends { id: string }>(entries: T[], ids: string[]) => entries.filter(({ id }) => ids.includes(id));
