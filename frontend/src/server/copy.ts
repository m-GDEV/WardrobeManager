import { addDays, type Day } from '../days';
import type { AllLists, Combination, ItemDetails, ItemSummary, Me, OutfitDetails, PlanDetails } from './api/types.gen';
import { apiVersion } from './api/version.gen';

/** What the phone keeps for when there is no connection. */
export type Copy = {
  /** Another version of the app may not understand it. */
  version: number;
  me: Me;
  lists: AllLists;
  items: ItemSummary[];
  details: ItemDetails[];
  outfits: OutfitDetails[];
  combinations: Combination[];
  plans: PlanDetails[];
  /** The days that plans is about. */
  from: Day;
  to: Day;
};

const DAYS = 49;

export async function makeCopy(get: <T>(path: string) => Promise<T>, today: Day): Promise<Copy> {
  const [from, to] = [addDays(today, -DAYS), addDays(today, DAYS)];
  const [me, lists, items, details, outfits, combinations, plans] = await Promise.all([
    get<Me>('/api/me'),
    get<AllLists>('/api/lists'),
    get<ItemSummary[]>('/api/items'),
    get<ItemDetails[]>(`/api/items/details?today=${today}`),
    get<OutfitDetails[]>('/api/outfits'),
    get<Combination[]>('/api/combinations'),
    get<PlanDetails[]>(`/api/plans?from=${from}&to=${to}`),
  ]);
  return { version: apiVersion, me, lists, items, details, outfits, combinations, plans, from, to };
}

export function readCopy(text: string | null): Copy | undefined {
  if (!text) return undefined;
  try {
    const copy = JSON.parse(text) as Copy;
    return copy.version === apiVersion ? copy : undefined;
  } catch {
    return undefined;
  }
}

/** The answer the server gave when the copy was made. Without one, the copy doesn't have it. */
export function answerFrom(copy: Copy, path: string): unknown {
  const [address = '', query = ''] = path.split('?');
  const whole: Record<string, unknown> = {
    '/api/me': copy.me,
    '/api/lists': copy.lists,
    '/api/items': copy.items,
    '/api/outfits': copy.outfits,
    '/api/combinations': copy.combinations,
  };
  if (address in whole) return whole[address];

  if (address === '/api/plans') {
    const { from = '', to = '' } = Object.fromEntries(query.split('&').map((part) => part.split('=')));
    // Days outside the copy aren't empty, they're unknown.
    return from >= copy.from && to <= copy.to ? copy.plans.filter(({ date }) => date >= from && date <= to) : undefined;
  }
  const [, kind, id] = /^\/api\/(items|outfits|plans)\/([^/]+)$/.exec(address) ?? [];
  const from: { id: string }[] = kind === 'items' ? copy.details : kind === 'outfits' ? copy.outfits : kind === 'plans' ? copy.plans : [];
  return from.find((one) => one.id === id);
}

/** The small photos that every screen needs, by the name of their file. Clothes in outfits may be deleted, and then they're not in the closet. */
export function photosOf({ items, outfits, plans }: Copy): { id: string; version: string }[] {
  const all = [...items, ...[...outfits, ...plans].flatMap((outfit) => outfit.items)];
  return [...new Map(all.map((item) => [item.photoId, { id: item.photoId, version: item.background === 'done' ? 'small-cutout' : 'small' }])).values()];
}
