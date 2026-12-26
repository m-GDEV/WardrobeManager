import { useLocalSearchParams, useRouter } from 'expo-router';
import type { AllLists, ItemDetails } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { ItemForm } from '@/ui/itemForm';
import { Screen } from '@/ui/screen';
import { Failed } from '@/ui/states';

export default function EditItem() {
  const { id, from } = useLocalSearchParams<{ id: string; from?: string }>();
  const router = useRouter();
  const item = useLoad<ItemDetails>(`/api/items/${id}`, 0, { isForm: true });
  const lists = useLoad<AllLists>('/api/lists');
  // Back to where the item was: beside the closet or on its own page.
  const back = from === 'closet' ? `/closet?item=${id}` as const : `/item/${id}` as const;
  const leave = () => router.dismissTo(back);

  return (
    <Screen title="Edit" back={back}>
      {(!item.data || !lists.data) && !!(item.problem || lists.problem) && (
        <Failed message={item.problem || lists.problem} retry={() => { void item.load(); void lists.load(); }} />
      )}
      {item.data && lists.data && <ItemForm item={item.data} lists={lists.data} reloadLists={lists.load} saved={leave} cancel={{ label: 'Cancel', onPress: leave }} />}
    </Screen>
  );
}
