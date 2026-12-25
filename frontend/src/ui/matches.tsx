import { Link, useRouter } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { sortItems } from '@/outfits';
import type { AllLists, Combination, ItemSummary } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { Icon } from './drawings';
import { Problem, useSubmit } from './form';
import { ItemPicture, labelOf } from './itemPicture';
import { useTheme } from './theme';

/** Clothes the user marked as going well with this item. */
export function Matches({ itemId, lists }: { itemId: string; lists: AllLists }) {
  const t = useTheme();
  const router = useRouter();
  const { data: all, load } = useLoad<Combination[]>('/api/combinations');
  const { data: closet } = useLoad<ItemSummary[]>('/api/items');
  const { problem, submit: remove } = useSubmit(async (id: string) => { await server.remove(`/api/combinations/${id}`); await load(); });
  if (!all || !closet) return null;

  const matches = all.filter(({ itemIds }) => itemIds.includes(itemId))
    // Items in Recently deleted aren't in the closet.
    .map(({ id, itemIds }) => ({ id, others: sortItems(closet.filter((item) => item.id !== itemId && itemIds.includes(item.id)), lists) }))
    .filter(({ others }) => others.length > 0);
  return (
    <View role="group" aria-label="Goes well with" style={{ gap: 12 }}>
      <Text role="heading" aria-level={2} style={{ color: t.text, fontSize: 19, fontWeight: '600' }}>Goes well with</Text>
      {matches.map(({ id, others }) => (
        <View key={id} style={styles.match}>
          <View style={styles.photos}>
            {others.map((item) => (
              <Link key={item.id} href={`/item/${item.id}`} asChild>
                <Pressable role="link" aria-label={labelOf(item)}><ItemPicture item={item} width={64} label="" /></Pressable>
              </Link>
            ))}
          </View>
          <Pressable role="button" aria-label={`Remove: ${others.map(labelOf).join(', ')}`} onPress={() => remove(id)} style={{ padding: 12 }}><Icon name="close" colour={t.quiet} /></Pressable>
        </View>
      ))}
      <Problem>{problem}</Problem>
      <Pressable role="button" onPress={() => router.push(`/item/${itemId}/matches`)} style={{ paddingVertical: 8, alignSelf: 'flex-start' }}>
        <Text style={{ color: t.accent, fontSize: 15 }}>{matches.length > 0 ? 'Add more' : 'Choose clothes that go with this'}</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  match: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 8 },
  photos: { flexDirection: 'row', flexWrap: 'wrap', gap: 6, flexShrink: 1 },
});
