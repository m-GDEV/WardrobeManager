import { StyleSheet, Text, View } from 'react-native';
import { arrange, sortItems } from '@/outfits';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { Dealt } from './motion';
import { Photo } from './photo';
import { useTheme } from './theme';

export const labelOf = (item: ItemSummary) => item.name ?? 'A piece of clothing';

/** The main photo of an item. While the item is in Recently deleted, it's faded and says so. */
export function ItemPicture({ item, width, height, label = labelOf(item) }: { item: ItemSummary; width: number; height?: number; label?: string }) {
  const t = useTheme();
  const photo = <Photo id={item.photoId} size="small" width={width} height={height} label={label} cutOut={item.background === 'done'} />;
  if (!item.deletedAt) return photo;
  return (
    <View style={{ backgroundColor: t.page }}>
      <View style={{ opacity: 0.3 }}>{photo}</View>
      <View style={styles.deleted}><Text style={{ color: t.text, backgroundColor: t.page, fontSize: 13, paddingHorizontal: 6, paddingVertical: 2 }}>Deleted</Text></View>
    </View>
  );
}

/** All clothes of an outfit in one picture of 4 by 5, from head to toe. */
export function OutfitPicture({ items, lists, width, isDealt = false }: { items: ItemSummary[]; lists: AllLists; width: number; isDealt?: boolean }) {
  const t = useTheme();
  const gap = 2;
  const height = width * 1.25;
  const sorted = sortItems(items, lists);
  const lines = arrange(sorted.length);
  const lineHeight = (height - gap * (lines.length - 1)) / lines.length;
  const hidden = sorted.length - 9;
  // Another outfit is dealt completely, also when some clothes stay.
  const turn = sorted.map(({ id }) => id).join();
  return (
    <View style={{ width, height, gap, backgroundColor: t.page }}>
      {lines.map((count, line) => {
        const start = lines.slice(0, line).reduce((sum, some) => sum + some, 0);
        return (
          <View key={line} style={{ flexDirection: 'row', gap }}>
            {sorted.slice(start, start + count).map((item, i) => {
              const picture = <ItemPicture key={item.id} item={item} width={(width - gap * (count - 1)) / count} height={lineHeight} label="" />;
              return isDealt ? <Dealt key={`${item.id} ${turn}`} at={start + i}>{picture}</Dealt> : picture;
            })}
          </View>
        );
      })}
      {hidden > 0 && <Text style={[styles.more, { color: t.onAccent, backgroundColor: t.accent }]}>+{hidden}</Text>}
    </View>
  );
}

const styles = StyleSheet.create({
  deleted: { position: 'absolute', top: 0, bottom: 0, left: 0, right: 0, alignItems: 'center', justifyContent: 'center' },
  more: { position: 'absolute', right: 0, bottom: 0, fontSize: 14, paddingHorizontal: 8, paddingVertical: 4 },
});
