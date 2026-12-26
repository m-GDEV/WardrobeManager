import type { AllLists, ItemSummary } from './api/types.gen';
import { useLoad } from './useLoad';

/** Everything the outfit builder needs. The problem is only there while something is missing. */
export function useCloset() {
  const closet = useLoad<ItemSummary[]>('/api/items');
  const lists = useLoad<AllLists>('/api/lists');
  return {
    closet: closet.data,
    lists: lists.data,
    problem: (!closet.data && closet.problem) || (!lists.data && lists.problem) || '',
    reloadLists: lists.load,
    load: async () => { await Promise.all([closet.load(), lists.load()]); },
  };
}
