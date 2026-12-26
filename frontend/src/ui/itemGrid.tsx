import { Link, type Href } from 'expo-router';
import { useEffect, useRef, type ComponentRef, type PropsWithChildren } from 'react';
import { Platform, Pressable, StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { chosenIn } from '@/lists';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { store } from '@/server/store';
import { pickWithSpace } from './choices';
import { Icon } from './drawings';
import { SIDE_WIDTH, useIsWide } from './layout';
import { Rise } from './motion';
import { Photo } from './photo';
import { PhotoPlaceholders } from './states';
import { useTheme } from './theme';

export const GAP = 12;

export const views = ['large', 'medium', 'small', 'list'] as const;
export type ClosetView = (typeof views)[number];
const widths = { large: 220, medium: 150, small: 105, list: 220 };
const fewest = { large: 2, medium: 3, small: 4, list: 2 };

/** How many photos fit next to each other. Pages that open from another one are narrower on a wide screen, and have no menu. */
export function useColumns(isInner: boolean, hasSide = false, view: ClosetView = 'large') {
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  const room = !isWide ? width - 40 : isInner ? 680 : Math.min(width - 230 - (hasSide ? SIDE_WIDTH : 0), 1200) - 80;
  const columns = Math.max(fewest[view], Math.floor(room / widths[view]));
  return { columns, size: Math.floor((room - GAP * (columns - 1)) / columns) };
}

type Props = {
  items?: ItemSummary[];
  lists?: AllLists;
  view?: ClosetView;
  isInner?: boolean;
  /** Shows the item beside the closet instead of opening its page. */
  isBeside?: boolean;
  /** The item beside the grid. */
  picked?: string;
};

/** Photos of clothes that open the item. Without items, it shows that they're loading. */
export function ItemGrid({ items, lists, view = 'large', isInner = false, isBeside, picked }: Props) {
  const { columns, size } = useColumns(isInner, !!picked, view);
  if (!items) return <PhotoPlaceholders columns={columns} size={size} gap={GAP} />;
  const isList = view === 'list';
  return (
    <View style={isList ? { maxWidth: 680 } : styles.grid}>
      {items.map((item, i) => (
        <Rise key={item.id} at={i}><Pick href={isBeside ? `/closet?item=${item.id}` : `/item/${item.id}`} isPicked={item.id === picked}>
          {isList && lists
            ? <Line item={item} lists={lists} />
            : <Photo id={item.photoId} size="small" width={size} label={item.name ?? 'A piece of clothing'} cutOut={item.background === 'done'} />}
        </Pick></Rise>
      ))}
    </View>
  );
}

function Pick({ href, isPicked, children }: PropsWithChildren<{ href: Href; isPicked: boolean }>) {
  const t = useTheme();
  const { width } = useWindowDimensions();
  const place = useRef<ComponentRef<typeof View>>(null);
  // The photos move when the item appears beside them, and then the chosen one could be out of sight.
  useEffect(() => {
    if (isPicked && Platform.OS === 'web') (place.current as unknown as HTMLElement | null)?.scrollIntoView({ block: 'nearest' });
  }, [isPicked, width]);
  return (
    <View ref={place}>
      <Link href={href} asChild><Pressable role="link" aria-current={isPicked || undefined}>{children}</Pressable></Link>
      {isPicked && <View style={{ position: 'absolute', inset: 0, borderWidth: 3, borderColor: t.accent, pointerEvents: 'none' }} />}
    </View>
  );
}

/** A small photo with what it is next to it. */
function Line({ item, lists }: { item: ItemSummary; lists: AllLists }) {
  const t = useTheme();
  const type = lists.categories.find(({ id }) => id === item.categoryId)?.name ?? 'No type yet';
  const colours = chosenIn(lists.colours, item.colourIds).map(({ name }) => name).join(', ');
  const details = [item.name && type, colours, item.size].filter(Boolean).join(' · ');
  return (
    <View style={[styles.line, { borderColor: t.line }]}>
      <Photo id={item.photoId} size="small" width={56} label="" cutOut={item.background === 'done'} />
      <View style={{ flex: 1, gap: 3 }}>
        <Text numberOfLines={1} style={{ color: t.text, fontSize: 16 }}>{item.name ?? type}</Text>
        {!!details && <Text numberOfLines={1} style={{ color: t.quiet, fontSize: 14 }}>{details}</Text>}
      </View>
      {item.isFavourite && <Icon name="heart" colour={t.accent} filled />}
    </View>
  );
}

const VIEW = 'closetView';
export const readView = (): ClosetView => views.find((view) => view === store.get(VIEW)) ?? 'large';
const viewNames: Record<ClosetView, string> = { large: 'Large photos', medium: 'Medium photos', small: 'Small photos', list: 'List' };

/** How the closet looks. The device remembers it. */
export function ViewPicker({ view, onChange }: { view: ClosetView; onChange: (view: ClosetView) => void }) {
  const t = useTheme();
  return (
    <View role="radiogroup" aria-label="View" style={{ flexDirection: 'row' }} {...pickWithSpace}>
      {views.map((id) => (
        <Pressable key={id} role="radio" aria-checked={id === view} aria-label={viewNames[id]} onPress={() => { store.set(VIEW, id); onChange(id); }} style={[styles.view, { borderColor: id === view ? t.accent : 'transparent' }]}>
          <Icon name={id} colour={id === view ? t.accent : t.quiet} />
        </Pressable>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: GAP },
  line: { flexDirection: 'row', alignItems: 'center', gap: 14, borderBottomWidth: 1, paddingVertical: 8, paddingRight: 8 },
  view: { padding: 9, borderWidth: 1 },
});
