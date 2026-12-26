import { Redirect, useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { kindFinder, newRow, newRows, type Row } from '@/outfits';
import type { AllLists, ItemDetails, ItemSummary } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useCloset } from '@/server/useCloset';
import { useLoad, useReloadWhile } from '@/server/useLoad';
import { similarItems, similarText } from '@/similar';
import { Button, Problem, useSubmit } from '@/ui/form';
import { ItemForm } from '@/ui/itemForm';
import { ItemPicture } from '@/ui/itemPicture';
import { useIsWide } from '@/ui/layout';
import { OutfitRows } from '@/ui/outfitRows';
import { Photo } from '@/ui/photo';
import { Screen } from '@/ui/screen';
import { Failed } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** Something in a shop, with the user's own clothes below it to try out. */
export default function TryOut() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const isWide = useIsWide();
  const { data: item, problem, load } = useLoad<ItemDetails>(`/api/items/${id}`, 0, { isForm: true });
  const all = useCloset();
  useReloadWhile(item?.photos[0]?.background === 'pending', load);
  const failed = (!item && problem) || all.problem;
  const photo = item?.photos[0];
  if (item && (item.ownership === 'owned' || item.deletedAt)) return <Redirect href={`/item/${id}`} />;

  return (
    // The key starts at the top again once the clothes are there.
    <Screen key={item?.categoryId ? 'try' : 'details'} title={item?.name ?? 'Thinking of buying'} back="/considering" footer={!!item?.categoryId && <Decide id={id} />}>
      {!!failed && <Failed message={failed} retry={() => { void load(); all.load(); }} />}
      {item && photo && all.closet && all.lists && (
        <View style={[styles.page, isWide && styles.sideBySide]}>
          <View style={!isWide && !!item.categoryId && styles.top}>
            <Photo id={photo.id} size="large" width={isWide || !item.categoryId ? 220 : 136} label={item.name ?? 'What you want to buy'} whole cutOut={photo.background === 'done'} />
            {!isWide && !!item.categoryId && <Similar item={item} closet={all.closet} lists={all.lists} />}
          </View>
          <View style={{ flex: isWide ? 1 : undefined, gap: 24 }}>
            {isWide && !!item.categoryId && <Similar item={item} closet={all.closet} lists={all.lists} />}
            {item.categoryId
              ? <Compare key={item.categoryId} item={item} closet={all.closet} lists={all.lists} />
              : <ItemForm item={item} lists={all.lists} reloadLists={all.reloadLists} isShort saved={() => void load()} saveLabel="Try it on" cancel={{ label: 'Decide later', onPress: () => router.dismissTo('/add') }} />}
          </View>
        </View>
      )}
    </Screen>
  );
}

/** What the user already owns that's like it. */
function Similar({ item, closet, lists }: { item: ItemDetails; closet: ItemSummary[]; lists: AllLists }) {
  const t = useTheme();
  const { items } = similarItems(item, closet);
  return (
    <View style={{ gap: 10, flexShrink: 1 }}>
      <Text role="status" style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>{similarText(item, closet, lists)}</Text>
      {items.length > 0 && (
        <View role="group" aria-label="Similar clothes" style={styles.similar}>
          {items.slice(0, 6).map((other) => <ItemPicture key={other.id} item={other} width={52} />)}
        </View>
      )}
    </View>
  );
}

/** Stays in place at the bottom, so the user can swipe and decide at any moment. */
function Decide({ id }: { id: string }) {
  const router = useRouter();
  const buy = useSubmit(async () => { await server.post(`/api/items/${id}/bought`); router.replace(`/item/${id}`); });
  const skip = useSubmit(async () => { await server.remove(`/api/items/${id}`); router.dismissTo('/add'); });
  const busy = buy.busy || skip.busy;
  return (
    <View style={{ gap: 10, maxWidth: 680, width: '100%', alignSelf: 'center' }}>
      <Problem>{buy.problem || skip.problem}</Problem>
      <View style={styles.decide}>
        <Button label="Bought it" onPress={buy.submit} disabled={busy} />
        <Button quiet label="Later" onPress={() => router.dismissTo('/add')} />
        <Button quiet label="Skip it" onPress={skip.submit} disabled={busy} />
      </View>
    </View>
  );
}

function Compare({ item, closet, lists }: { item: ItemDetails; closet: ItemSummary[]; lists: AllLists }) {
  const t = useTheme();
  // Its own row stays out of sight, but it counts: a jacket from the shop needs no second jacket.
  const [pinned] = useState(() => newRow(kindFinder(lists)(item), item.id));
  const [rows, setRows] = useState<Row[]>(() => [pinned, ...newRows(closet, lists, item).filter(({ itemId }) => itemId !== item.id)]);
  return (
    <>
      <Text role="heading" aria-level={2} style={{ color: t.text, fontSize: 19, fontWeight: '600' }}>Try it with your clothes</Text>
      <OutfitRows closet={closet} lists={lists} before={[]} rows={rows} onChange={setRows} pinned={pinned.key} />
    </>
  );
}

const styles = StyleSheet.create({
  page: { gap: 24, maxWidth: 560, width: '100%' },
  sideBySide: { flexDirection: 'row', gap: 40, maxWidth: 760 },
  top: { flexDirection: 'row', gap: 16 },
  decide: { flexDirection: 'row', gap: 10, justifyContent: 'center' },
  similar: { flexDirection: 'row', flexWrap: 'wrap', gap: 6 },
});
