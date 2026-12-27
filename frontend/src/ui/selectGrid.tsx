import { Pressable, StyleSheet, Text, View } from 'react-native';
import type { ItemSummary } from '@/server/api/types.gen';
import { pickWithSpace } from './choices';
import { GAP } from './itemGrid';
import { Photo } from './photo';
import { useTheme } from './theme';

type Props = {
  label: string;
  items: ItemSummary[];
  size: number;
  chosen: string[];
  onToggle: (id: string) => void;
  /** With this, a photo opens its item, and the box in the corner selects it. Once something is selected, photos select too. */
  onOpen?: (id: string) => void;
  noteOf?: (item: ItemSummary) => string | undefined;
};

/** Photos of clothes to choose several from. */
export function SelectGrid({ label, items, size, chosen, onToggle, onOpen, noteOf }: Props) {
  const t = useTheme();
  const opens = onOpen && chosen.length === 0 ? onOpen : undefined;
  return (
    <View role="group" aria-label={label} style={styles.grid} {...pickWithSpace}>
      {items.map((item, i) => {
        const isChosen = chosen.includes(item.id);
        const note = noteOf?.(item);
        const name = item.name ?? `Item ${i + 1}${note ? `, ${note}` : ''}`;
        const toggle = () => onToggle(item.id);
        const check = <Text style={[styles.check, isChosen ? { backgroundColor: t.accent, borderColor: t.accent, color: t.onAccent } : { backgroundColor: t.page, borderColor: t.fieldLine }]}>{isChosen ? '✓' : ''}</Text>;
        const box = { role: 'checkbox', 'aria-checked': isChosen, 'aria-label': name, onPress: toggle } as const;
        return (
          <View key={item.id}>
            <Pressable {...(opens ? { role: 'link', 'aria-label': `Open ${name}`, onPress: () => opens(item.id) } as const : box)} style={{ gap: 6 }}>
              <View style={{ borderWidth: 4, borderColor: isChosen ? t.accent : 'transparent' }}>
                <Photo id={item.photoId} size="small" width={size - 8} label="" cutOut={item.background === 'done'} />
                {!opens && (isChosen || !!onOpen) && <View style={styles.corner}>{check}</View>}
              </View>
              {!!note && <Text numberOfLines={1} style={{ color: t.quiet, fontSize: 14, width: size }}>{note}</Text>}
            </Pressable>
            {opens && <Pressable {...box} style={[styles.corner, { top: 4, right: 4 }]}>{check}</Pressable>}
          </View>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: GAP },
  // Larger than the box, so it's easy to hit.
  corner: { position: 'absolute', top: 0, right: 0, paddingLeft: 14, paddingBottom: 14, padding: 6 },
  check: { width: 30, height: 30, borderWidth: 1, lineHeight: 28, textAlign: 'center', fontSize: 18 },
});
