import { useLocalSearchParams, useRouter } from 'expo-router';
import type { AllLists, ItemSummary, SavedOutfit } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { OutfitForm } from '@/ui/outfitForm';
import { Screen } from '@/ui/screen';
import { Empty, Failed } from '@/ui/states';

export default function NewOutfit() {
  const router = useRouter();
  const { item } = useLocalSearchParams<{ item?: string }>();
  const { data: closet, problem, load } = useLoad<ItemSummary[]>('/api/items');
  const { data: lists, problem: listProblem, load: loadLists } = useLoad<AllLists>('/api/lists');
  const failed = (!closet && problem) || (!lists && listProblem);

  return (
    <Screen title="New outfit" back="/outfits">
      {!!failed && <Failed message={failed} retry={() => { void load(); void loadLists(); }} />}
      {closet?.length === 0 && <Empty drawing="outfit" title="No clothes yet" text="Outfits start with clothes. Add a few first." action={{ label: 'Add clothes', href: '/add' }} />}
      {!!closet?.length && lists && (
        <OutfitForm
          closet={closet}
          lists={lists}
          first={closet.find(({ id }) => id === item)}
          save={async (outfit) => {
            const saved: SavedOutfit = await (await server.post('/api/outfits', outfit)).json();
            router.replace(`/outfit/${saved.id}`);
          }}
        />
      )}
    </Screen>
  );
}
