import { useLocalSearchParams, useRouter } from 'expo-router';
import type { AllLists, ItemSummary, OutfitDetails } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { OutfitForm } from '@/ui/outfitForm';
import { Screen } from '@/ui/screen';
import { Failed } from '@/ui/states';

export default function EditOutfit() {
  const router = useRouter();
  const { id } = useLocalSearchParams<{ id: string }>();
  const outfit = useLoad<OutfitDetails>(`/api/outfits/${id}`);
  const closet = useLoad<ItemSummary[]>('/api/items');
  const lists = useLoad<AllLists>('/api/lists');
  const failed = [outfit, closet, lists].find(({ data, problem }) => !data && problem);

  return (
    <Screen title="Edit outfit" back={`/outfit/${id}`}>
      {failed && <Failed message={failed.problem} retry={() => { for (const { load } of [outfit, closet, lists]) void load(); }} />}
      {outfit.data && closet.data && lists.data && (
        <OutfitForm
          closet={closet.data}
          lists={lists.data}
          outfit={outfit.data}
          save={async (changed) => { await server.put(`/api/outfits/${id}`, changed); router.dismissTo(`/outfit/${id}`); }}
        />
      )}
    </Screen>
  );
}
