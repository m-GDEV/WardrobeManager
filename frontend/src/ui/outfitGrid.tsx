import { Pressable, Text, View } from 'react-native';
import { countItems } from '@/lists';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { GAP } from './itemGrid';
import { OutfitPicture } from './itemPicture';
import { useTheme } from './theme';

type Outfit = { id: string; name: string | null; items: ItemSummary[]; note?: string };

/** Pictures of outfits that open or choose one. */
export function OutfitGrid({ outfits, lists, size, onPress, role = 'link', disabled }: { outfits: Outfit[]; lists: AllLists; size: number; onPress: (id: string) => void; role?: 'link' | 'button'; disabled?: boolean }) {
  const t = useTheme();
  return (
    <View style={{ flexDirection: 'row', flexWrap: 'wrap', columnGap: GAP, rowGap: 20 }}>
      {outfits.map(({ id, name, items, note }) => (
        <Pressable key={id} role={role} disabled={disabled} aria-label={[name ?? `Outfit with ${countItems(items.length)}`, note].filter(Boolean).join(', ')} onPress={() => onPress(id)} style={{ width: size, gap: 6 }}>
          <View style={{ opacity: note ? 0.45 : 1 }}><OutfitPicture items={items} lists={lists} width={size} /></View>
          {!!(name ?? note) && <Text numberOfLines={1} style={{ color: note ? t.quiet : t.text, fontSize: 15 }}>{[name, note].filter(Boolean).join(' · ')}</Text>}
        </Pressable>
      ))}
    </View>
  );
}
