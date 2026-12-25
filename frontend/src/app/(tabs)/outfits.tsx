import { Link } from 'expo-router';
import { Pressable, Text, View } from 'react-native';
import type { AllLists, ItemSummary, OutfitDetails } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { GAP, useColumns } from '@/ui/itemGrid';
import { OutfitPicture } from '@/ui/itemPicture';
import { Screen } from '@/ui/screen';
import { Empty, Failed, PhotoPlaceholders, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

export default function Outfits() {
  const t = useTheme();
  const { columns, size } = useColumns(false);
  const { data: outfits, problem, load } = useLoad<OutfitDetails[]>('/api/outfits');
  const { data: lists } = useLoad<AllLists>('/api/lists');
  const { data: closet } = useLoad<ItemSummary[]>('/api/items');

  return (
    <Screen title="Outfits" bar={!!problem && !!outfits && <ProblemBar message={problem} retry={load} />}>
      {!outfits && (problem ? <Failed message={problem} retry={load} /> : <PhotoPlaceholders columns={columns} size={size} gap={GAP} />)}
      {outfits?.length === 0 && closet && (closet.length === 0
        ? <Empty drawing="outfit" title="No outfits yet" text="Add a few clothes first, then put them together here." action={{ label: 'Add clothes', href: '/add' }} />
        : <Empty drawing="outfit" title="No outfits yet" text="Swipe through your clothes and see what goes together." action={{ label: 'Build an outfit', href: '/outfit/new' }} />)}
      {!!outfits?.length && lists && (
        <>
          <Link href="/outfit/new" style={{ backgroundColor: t.accent, color: t.onAccent, fontSize: 16, textAlign: 'center', paddingVertical: 15, paddingHorizontal: 28, alignSelf: 'stretch', maxWidth: 460 }}>Build an outfit</Link>
          <View style={{ flexDirection: 'row', flexWrap: 'wrap', columnGap: GAP, rowGap: 20 }}>
            {outfits.map(({ id, name, items }) => (
              <Link key={id} href={`/outfit/${id}`} asChild>
                <Pressable role="link" aria-label={name ?? `Outfit with ${items.length === 1 ? 'one item' : `${items.length} items`}`} style={{ width: size, gap: 6 }}>
                  <OutfitPicture items={items} lists={lists} width={size} />
                  {!!name && <Text numberOfLines={1} style={{ color: t.text, fontSize: 15 }}>{name}</Text>}
                </Pressable>
              </Link>
            ))}
          </View>
        </>
      )}
    </Screen>
  );
}
