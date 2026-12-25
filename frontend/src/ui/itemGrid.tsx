import { Link } from 'expo-router';
import { useEffect, useRef, type ComponentRef } from 'react';
import { Platform, Pressable, View, useWindowDimensions } from 'react-native';
import type { ItemSummary } from '@/server/api/types.gen';
import { SIDE_WIDTH, useIsWide } from './layout';
import { Photo } from './photo';
import { PhotoPlaceholders } from './states';
import { useTheme } from './theme';

export const GAP = 12;

/** How many photos fit next to each other. Pages that open from another one are narrower on a wide screen, and have no menu. */
export function useColumns(isInner: boolean, hasSide = false) {
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  const room = !isWide ? width - 40 : isInner ? 680 : Math.min(width - 230 - (hasSide ? SIDE_WIDTH : 0), 1200) - 80;
  const columns = Math.max(2, Math.floor(room / 220));
  return { columns, size: Math.floor((room - GAP * (columns - 1)) / columns) };
}

type Props = {
  items?: ItemSummary[];
  isInner?: boolean;
  /** Shows the item beside the closet instead of opening its page. */
  isBeside?: boolean;
  /** The item beside the grid. */
  picked?: string;
};

/** Photos of clothes that open the item. Without items, it shows that they're loading. */
export function ItemGrid({ items, isInner = false, isBeside, picked }: Props) {
  const { columns, size } = useColumns(isInner, !!picked);
  if (!items) return <PhotoPlaceholders columns={columns} size={size} gap={GAP} />;
  return (
    <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: GAP }}>
      {items.map((item) => (isBeside ? <Pick key={item.id} item={item} size={size} isPicked={item.id === picked} /> : (
        <Link key={item.id} href={`/item/${item.id}`} asChild>
          <Pressable role="link"><Photo id={item.photoId} size="small" width={size} label={item.name ?? 'A piece of clothing'} cutOut={item.background === 'done'} /></Pressable>
        </Link>
      )))}
    </View>
  );
}

function Pick({ item, size, isPicked }: { item: ItemSummary; size: number; isPicked: boolean }) {
  const t = useTheme();
  const place = useRef<ComponentRef<typeof View>>(null);
  // The photos move when the item appears beside them, and then the chosen one could be out of sight.
  useEffect(() => {
    if (isPicked && Platform.OS === 'web') (place.current as unknown as HTMLElement | null)?.scrollIntoView({ block: 'nearest' });
  }, [isPicked, size]);
  return (
    <View ref={place}>
      <Link href={`/closet?item=${item.id}`} asChild>
        <Pressable role="link" aria-current={isPicked}><Photo id={item.photoId} size="small" width={size} label={item.name ?? 'A piece of clothing'} cutOut={item.background === 'done'} /></Pressable>
      </Link>
      {isPicked && <View style={{ position: 'absolute', inset: 0, borderWidth: 3, borderColor: t.accent, pointerEvents: 'none' }} />}
    </View>
  );
}
