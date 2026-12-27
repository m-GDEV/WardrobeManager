import { useRouter } from 'expo-router';
import { Pressable, View } from 'react-native';
import type { ItemSummary } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { GAP, useColumns } from '@/ui/itemGrid';
import { ItemPicture, labelOf } from '@/ui/itemPicture';
import { Screen } from '@/ui/screen';
import { Empty, Failed, PhotoPlaceholders, ProblemBar } from '@/ui/states';

/** Everything the user hasn't decided about yet. */
export default function Considering() {
  const router = useRouter();
  const { columns, size } = useColumns(true);
  const { data: items, problem, load } = useLoad<ItemSummary[]>('/api/items/considering');
  return (
    <Screen title="Thinking of buying" back="/add" bar={!!problem && !!items && <ProblemBar message={problem} retry={load} />}>
      {!items && (problem ? <Failed message={problem} retry={load} /> : <PhotoPlaceholders columns={columns} size={size} gap={GAP} />)}
      {items?.length === 0 && <Empty drawing="hanger" title="Nothing to decide" text="In a shop, take a photo of something and see what it goes with." action={{ label: 'Go to Add', href: '/add' }} />}
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: GAP }}>
        {items?.map((item) => (
          <Pressable key={item.id} role="link" aria-label={labelOf(item)} onPress={() => router.push(`/considering/${item.id}`)}><ItemPicture item={item} width={size} label="" /></Pressable>
        ))}
      </View>
    </Screen>
  );
}
