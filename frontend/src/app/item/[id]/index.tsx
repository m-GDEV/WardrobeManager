import { Redirect, useLocalSearchParams, useRouter } from 'expo-router';
import { Favourite, ItemView, useItem } from '@/ui/itemView';
import { Screen } from '@/ui/screen';
import { Failed, ProblemBar } from '@/ui/states';

export default function Item() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const { item, lists, problem, load, failed, retry, title } = useItem(id);

  if (item?.ownership === 'considering' && !item.deletedAt) return <Redirect href={`/considering/${id}`} />;
  return (
    <Screen
      title={title}
      back={item?.deletedAt ? '/deleted' : '/closet'}
      bar={!!problem && !failed && <ProblemBar message={problem} retry={load} />}
      action={!!item && !item.deletedAt && <Favourite key={String(item.isFavourite)} item={item} />}>
      {!!failed && <Failed message={failed} retry={retry} />}
      {item && lists && <ItemView item={item} lists={lists} title={title} load={load} deleted={() => router.dismissTo('/closet')} />}
    </Screen>
  );
}
