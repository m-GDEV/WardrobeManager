import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import type { AllLists, ItemDetails, ItemSummary } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { failedOf, useLoad } from '@/server/useLoad';
import { Problem, useSubmit } from '@/ui/form';
import { ItemForm } from '@/ui/itemForm';
import { useIsWide } from '@/ui/layout';
import { Photo } from '@/ui/photo';
import { Screen } from '@/ui/screen';
import { Failed } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** Goes through the unfinished items one by one, or shows only the one that was asked for. */
export default function ReviewDetails() {
  const t = useTheme();
  const router = useRouter();
  const { item: asked } = useLocalSearchParams<{ item?: string }>();
  const { data: all, problem, load } = useLoad<ItemSummary[]>('/api/items');
  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists, load: reloadLists } = allLists;
  const { failed, retry } = failedOf({ data: all, problem, load }, allLists);
  // The list from when the page opened, so it doesn't shift while the user works through it.
  const [ids, setIds] = useState<string[] | undefined>(asked ? [asked] : undefined);
  const [at, setAt] = useState(0);
  if (all && !ids) setIds(all.filter((item) => item.needsReview).map((item) => item.id));

  const id = ids?.[at];
  const next = () => (ids && at + 1 < ids.length ? setAt(at + 1) : router.dismissTo('/review'));
  return (
    <Screen title="Details" back="/review">
      {!!failed && <Failed message={failed} retry={retry} />}
      {ids && id && lists && (
        <>
          {!asked && <Text role="status" style={{ color: t.quiet, fontSize: 16 }}>{at + 1} of {ids.length}</Text>}
          <OneItem key={id} id={id} lists={lists} reloadLists={reloadLists} next={next} isOnly={!!asked} />
        </>
      )}
      {ids?.length === 0 && <Text style={{ color: t.text, fontSize: 16 }}>Every item has its details.</Text>}
    </Screen>
  );
}

function OneItem({ id, lists, reloadLists, next, isOnly }: { id: string; lists: AllLists; reloadLists: () => Promise<void>; next: () => void; isOnly: boolean }) {
  const isWide = useIsWide();
  const { data: item, problem, load } = useLoad<ItemDetails>(`/api/items/${id}`, 0, { isForm: true });
  const finish = useSubmit(async () => { await server.put('/api/items/complete', { itemIds: [id], isComplete: true }); next(); });
  if (!item) return problem ? <Failed message={problem} retry={load} /> : null;
  return (
    <View style={[styles.item, isWide && styles.sideBySide]}>
      <Photo id={item.photos[0]!.id} size="large" width={isWide ? 260 : 200} label={item.name ?? 'This item'} whole cutOut={item.photos[0]!.background === 'done'} />
      <View style={{ flex: 1, gap: 14 }}>
        <Problem>{finish.problem}</Problem>
        <ItemForm
          item={item}
          lists={lists}
          reloadLists={reloadLists}
          saved={next}
          saveLabel={isOnly ? 'Save' : 'Save and next'}
          extra={{ label: 'Mark as finished', onPress: finish.submit }}
          cancel={{ label: isOnly ? 'Cancel' : 'Skip for now', onPress: next }}
        />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  item: { gap: 20 },
  sideBySide: { flexDirection: 'row', gap: 32 },
});
