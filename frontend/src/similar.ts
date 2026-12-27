import type { AllLists, ItemDetails, ItemSummary } from './server/api/types.gen';
import { chosenIn, groupNames } from './lists';

/** Clothes of the same type. Those that share a colour come first. */
export function similarItems({ categoryId, colourIds }: Pick<ItemDetails, 'categoryId' | 'colourIds'>, closet: ItemSummary[]) {
  const shared = (item: ItemSummary) => item.colourIds.filter((id) => colourIds.includes(id)).length;
  const sameType = categoryId ? closet.filter((item) => item.categoryId === categoryId) : [];
  return { items: [...sameType].sort((a, b) => shared(b) - shared(a)), sameColour: sameType.filter((item) => shared(item) > 0).length };
}

/** For example: You own 4 of this type (T-shirt), and 2 of them share a colour (Navy). */
export function similarText(item: Pick<ItemDetails, 'categoryId' | 'colourIds'>, closet: ItemSummary[], lists: AllLists): string {
  const { items, sameColour } = similarItems(item, closet);
  const category = lists.categories.find(({ id }) => id === item.categoryId);
  if (!category) return '';
  // An unspecified type is about the whole kind.
  const type = category.isDefaultForGroup ? groupNames[category.group] : category.name;
  if (items.length === 0) return `You don't own anything like this yet (${type}).`;
  const colours = chosenIn(lists.colours, item.colourIds).map(({ name }) => name).join(' or ');
  const ofColour = colours && (sameColour === 0 ? ` None in ${colours}.` : ` ${sameColour} in ${colours}.`);
  return `You already own ${items.length} like this (${type}).${ofColour}`;
}
