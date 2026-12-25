import { Link } from 'expo-router';
import { Pressable, View, useWindowDimensions } from 'react-native';
import type { ItemSummary } from '@/server/api/types.gen';
import { useIsWide } from './layout';
import { Photo } from './photo';
import { PhotoPlaceholders } from './states';

export const GAP = 12;

/** How many photos fit next to each other. Pages that open from another one are narrower on a wide screen, and have no menu. */
export function useColumns(isInner: boolean) {
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  const room = !isWide ? width - 40 : isInner ? 680 : Math.min(width - 230, 1200) - 80;
  const columns = Math.max(2, Math.floor(room / 220));
  return { columns, size: Math.floor((room - GAP * (columns - 1)) / columns) };
}

/** Photos of clothes that open the item. Without items, it shows that they're loading. */
export function ItemGrid({ items, isInner = false }: { items?: ItemSummary[]; isInner?: boolean }) {
  const { columns, size } = useColumns(isInner);
  if (!items) return <PhotoPlaceholders columns={columns} size={size} gap={GAP} />;
  return (
    <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: GAP }}>
      {items.map((item) => (
        <Link key={item.id} href={`/item/${item.id}`} asChild>
          <Pressable role="link"><Photo id={item.photoId} size="small" width={size} label={item.name ?? 'A piece of clothing'} cutOut={item.background === 'done'} /></Pressable>
        </Link>
      ))}
    </View>
  );
}
