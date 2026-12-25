import { useLocalSearchParams, useRouter } from 'expo-router';
import type { AllLists, ItemDetails } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { ItemForm } from '@/ui/itemForm';
import { Screen } from '@/ui/screen';
import { Failed } from '@/ui/states';

export default function EditItem() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const item = useLoad<ItemDetails>(`/api/items/${id}`, 0, { isForm: true });
  const lists = useLoad<AllLists>('/api/lists');
  const leave = () => router.dismissTo(`/item/${id}`);

  return (
    <Screen title="Edit" back={`/item/${id}`}>
      {(!item.data || !lists.data) && !!(item.problem || lists.problem) && (
        <Failed message={item.problem || lists.problem} retry={() => { void item.load(); void lists.load(); }} />
      )}
      {item.data && lists.data && <ItemForm item={item.data} lists={lists.data} saved={leave} cancel={{ label: 'Cancel', onPress: leave }} />}
    </Screen>
  );
}
