import { useLocalSearchParams, useRouter } from 'expo-router';
import type { SavedOutfit } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useCloset } from '@/server/useCloset';
import { OutfitForm } from '@/ui/outfitForm';
import { Screen } from '@/ui/screen';
import { Empty, Failed } from '@/ui/states';

export default function NewOutfit() {
  const router = useRouter();
  const { item } = useLocalSearchParams<{ item?: string }>();
  const { closet, lists, problem, load } = useCloset();

  return (
    <Screen title="New outfit" back="/outfits">
      {!!problem && <Failed message={problem} retry={load} />}
      {closet?.length === 0 && <Empty drawing="outfit" title="No clothes yet" text="Outfits start with clothes. Add a few first." action={{ label: 'Add clothes', href: '/add' }} />}
      {!!closet?.length && lists && (
        <OutfitForm
          closet={closet}
          lists={lists}
          first={closet.find(({ id }) => id === item)}
          name=""
          save={async (itemIds, name) => {
            const saved: SavedOutfit = await (await server.post('/api/outfits', { name, itemIds })).json();
            router.replace(`/outfit/${saved.id}`);
          }}
        />
      )}
    </Screen>
  );
}
