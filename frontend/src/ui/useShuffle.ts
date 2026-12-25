import { cleanFilters, describeFilters, filterItems, forOutfit } from '@/filters';
import { kindName } from '@/outfits';
import type { AllLists, Combination, ItemSummary } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { canShuffle, shuffleNew, type Shuffled } from '@/shuffle';
import { readFilters } from './filterBar';

export const missText = ({ misses }: Shuffled) =>
  (misses.length === 0 ? '' : `Nothing under ${misses.map(kindName).join(' or ')} fits your filters, so that's a random pick.`);

/** Clothes that go well together. Without an answer, shuffling still works, only without preferring them. */
export const useTogether = () => useLoad<Combination[]>('/api/combinations').data?.map(({ itemIds }) => itemIds) ?? [];

/** Shuffles whole outfits, with the filters the user last chose in the outfit builder. */
export function useShuffle(closet: ItemSummary[], lists: AllLists) {
  const together = useTogether();
  const filters = forOutfit(cleanFilters(readFilters('outfit'), lists));
  const found = filterItems(closet, lists, filters);
  return {
    canShuffle: canShuffle({ closet, lists }),
    filterText: describeFilters(filters, lists),
    shuffle: (avoid?: string[]) => shuffleNew({ closet, found, lists, together }, avoid),
  };
}
