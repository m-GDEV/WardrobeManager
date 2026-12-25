import { Pressable, StyleSheet, Text, View } from 'react-native';
import type { ItemSummary } from '@/server/api/types.gen';
import { pickWithSpace } from './choices';
import { GAP } from './itemGrid';
import { Photo } from './photo';
import { useTheme } from './theme';

/** Photos of clothes to choose several from. */
export function SelectGrid({ label, items, size, chosen, onToggle, noteOf }: { label: string; items: ItemSummary[]; size: number; chosen: string[]; onToggle: (id: string) => void; noteOf?: (item: ItemSummary) => string | undefined }) {
  const t = useTheme();
  return (
    <View role="group" aria-label={label} style={styles.grid} {...pickWithSpace}>
      {items.map((item, i) => {
        const isChosen = chosen.includes(item.id);
        const note = noteOf?.(item);
        return (
          <Pressable key={item.id} role="checkbox" aria-checked={isChosen} aria-label={item.name ?? `Item ${i + 1}${note ? `, ${note}` : ''}`} onPress={() => onToggle(item.id)} style={{ gap: 6 }}>
            <View style={{ borderWidth: 4, borderColor: isChosen ? t.accent : 'transparent' }}>
              <Photo id={item.photoId} size="small" width={size - 8} label="" cutOut={item.background === 'done'} />
              {isChosen && <Text style={[styles.check, { backgroundColor: t.accent, color: t.onAccent }]}>✓</Text>}
            </View>
            {!!note && <Text numberOfLines={1} style={{ color: t.quiet, fontSize: 14, width: size }}>{note}</Text>}
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: GAP },
  check: { position: 'absolute', top: 0, right: 0, width: 32, height: 32, lineHeight: 32, textAlign: 'center', fontSize: 18 },
});
