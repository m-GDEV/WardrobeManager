import { useRouter } from 'expo-router';
import { View } from 'react-native';
import type { AllLists, ItemSummary, OutfitDetails } from '@/server/api/types.gen';
import { failedOf, useLoad } from '@/server/useLoad';
import { Button } from '@/ui/form';
import { GAP, useColumns } from '@/ui/itemGrid';
import { OutfitGrid } from '@/ui/outfitGrid';
import { Screen } from '@/ui/screen';
import { Empty, Failed, PhotoPlaceholders, ProblemBar } from '@/ui/states';

export default function Outfits() {
  const router = useRouter();
  const { columns, size } = useColumns(false);
  const { data: outfits, problem, load } = useLoad<OutfitDetails[]>('/api/outfits');
  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists } = allLists;
  const allItems = useLoad<ItemSummary[]>('/api/items');
  const { data: closet } = allItems;
  const { failed, retry } = failedOf({ data: outfits, problem, load }, allLists, allItems);

  return (
    <Screen title="Outfits" bar={!!problem && !failed && <ProblemBar message={problem} retry={load} />}>
      {!!failed && <Failed message={failed} retry={retry} />}
      {!(outfits && lists && closet) && !failed && <PhotoPlaceholders columns={columns} size={size} gap={GAP} />}
      {outfits?.length === 0 && closet && (closet.length === 0
        ? <Empty drawing="outfit" title="No outfits yet" text="Add a few clothes first, then put them together here." action={{ label: 'Add clothes', href: '/add' }} />
        : <Empty drawing="outfit" title="No outfits yet" text="Swipe through your clothes and see what goes together." action={{ label: 'Build an outfit', href: '/outfit/new' }} />)}
      {!!outfits?.length && lists && (
        <>
          <View style={{ maxWidth: 460, width: '100%' }}><Button label="Build an outfit" onPress={() => router.push('/outfit/new')} /></View>
          <OutfitGrid rises outfits={outfits} lists={lists} size={size} onPress={(id) => router.push(`/outfit/${id}`)} />
        </>
      )}
    </Screen>
  );
}
