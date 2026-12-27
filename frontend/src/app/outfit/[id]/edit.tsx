import { useLocalSearchParams, useRouter } from 'expo-router';
import type { OutfitDetails } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useCloset } from '@/server/useCloset';
import { useLoad } from '@/server/useLoad';
import { OutfitForm } from '@/ui/outfitForm';
import { Screen } from '@/ui/screen';
import { Failed } from '@/ui/states';

export default function EditOutfit() {
  const router = useRouter();
  const { id } = useLocalSearchParams<{ id: string }>();
  const { data: outfit, problem, load } = useLoad<OutfitDetails>(`/api/outfits/${id}`, 0, { isForm: true });
  const all = useCloset();
  const failed = (!outfit && problem) || all.problem;

  return (
    <Screen title="Edit outfit" back={`/outfit/${id}`}>
      {!!failed && <Failed message={failed} retry={() => { void load(); all.load(); }} />}
      {outfit && all.closet && all.lists && (
        <OutfitForm
          closet={all.closet}
          lists={all.lists}
          before={outfit.items}
          name={outfit.name ?? ''}
          save={async (itemIds, name) => { await server.put(`/api/outfits/${id}`, { name, itemIds }); router.dismissTo(`/outfit/${id}`); }}
        />
      )}
    </Screen>
  );
}
