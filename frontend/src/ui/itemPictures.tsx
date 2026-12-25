import { Link } from 'expo-router';
import { Pressable, View, useWindowDimensions } from 'react-native';
import { sortItems } from '@/outfits';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { GAP } from './itemGrid';
import { ItemPicture } from './itemPicture';
import { useIsWide } from './layout';

/** The clothes of one outfit, from head to toe. Each opens its own page. */
export function ItemPictures({ items, lists }: { items: ItemSummary[]; lists: AllLists }) {
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  const columns = isWide ? 3 : 2;
  const size = Math.floor(((isWide ? 680 : width - 40) - GAP * (columns - 1)) / columns);
  return (
    <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: GAP }}>
      {sortItems(items, lists).map((item) => (
        <Link key={item.id} href={`/item/${item.id}`} asChild>
          <Pressable role="link"><ItemPicture item={item} width={size} /></Pressable>
        </Link>
      ))}
    </View>
  );
}

export const deletedNote = (items: ItemSummary[]) => {
  const count = items.filter((item) => item.deletedAt).length;
  if (count === 0) return '';
  return count === 1 ? 'One item is in Recently deleted. Restore it, or swap it for another one.' : `${count} items are in Recently deleted. Restore them, or swap them for others.`;
};
