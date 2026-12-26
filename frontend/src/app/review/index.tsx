import { useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { countItems } from '@/lists';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { failedOf, useLoad } from '@/server/useLoad';
import { Choices } from '@/ui/choices';
import { Button, Problem, useSubmit } from '@/ui/form';
import { GAP, useColumns } from '@/ui/itemGrid';
import { TypePicker } from '@/ui/itemForm';
import { Screen } from '@/ui/screen';
import { SelectGrid } from '@/ui/selectGrid';
import { Empty, Failed, PhotoPlaceholders, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** Unfinished items. Several can get their type at once, and then each one gets its other details. */
export default function Review() {
  const t = useTheme();
  const router = useRouter();
  const { columns, size } = useColumns(true);
  const { data: all, problem, load } = useLoad<ItemSummary[]>('/api/items');
  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists, load: reloadLists } = allLists;
  const { failed, retry } = failedOf({ data: all, problem, load }, allLists);
  const [wanted, setWanted] = useState<'noType' | 'all'>('noType');
  const [selected, setSelected] = useState<string[]>([]);

  const items = all?.filter((item) => item.needsReview);
  const withoutType = items?.filter((item) => !item.categoryId) ?? [];
  // Once every item has a type, there is only one list left.
  const shown = withoutType.length > 0 && wanted === 'noType' ? withoutType : items;
  const chosen = shown?.filter((item) => selected.includes(item.id)).map((item) => item.id) ?? [];
  const toggle = (id: string) => setSelected((now) => (now.includes(id) ? now.filter((other) => other !== id) : [...now, id]));
  const done = async () => { await load(); setSelected([]); };

  return (
    <Screen
      title="To review"
      back="/closet"
      bar={!!problem && !failed && <ProblemBar message={problem} retry={load} />}
      footer={chosen.length > 0 && !!lists && <SelectionPanel ids={chosen} lists={lists} reloadLists={reloadLists} done={done} clear={() => setSelected([])} />}>
      {!!failed && <Failed message={failed} retry={retry} />}
      {!items && !failed && <PhotoPlaceholders columns={columns} size={size} gap={GAP} />}
      {items?.length === 0 && <Empty drawing="hanger" title="All done" text="Every item has its details." action={{ label: 'Open your closet', href: '/closet' }} />}
      {!!items?.length && shown && (
        <>
          <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24 }}>Press a photo to fill in its details. To set the type of several at once, select them with the box in the corner.</Text>
          {withoutType.length > 0 && withoutType.length < items.length && (
            <Choices
              label="Which items"
              options={[{ id: 'noType', label: `No type yet (${withoutType.length})` }, { id: 'all', label: `All (${items.length})` }]}
              chosen={[wanted]}
              onChange={([next]) => { if (next) { setWanted(next); setSelected([]); } }}
            />
          )}
          <Button quiet label={items.length === 1 ? 'Fill it in' : `Go through all ${items.length} one by one`} onPress={() => router.push('/review/details')} />
          <SelectGrid label="Unfinished clothes" items={shown} size={size} chosen={chosen} onToggle={toggle} onOpen={(id) => router.push(`/review/details?item=${id}`)} noteOf={(item) => lists?.categories.find((category) => category.id === item.categoryId)?.name} />
        </>
      )}
    </Screen>
  );
}

function SelectionPanel({ ids, lists, reloadLists, done, clear }: { ids: string[]; lists: AllLists; reloadLists: () => Promise<void>; done: () => Promise<void>; clear: () => void }) {
  const t = useTheme();
  const [isPicking, setIsPicking] = useState(false);
  const [categoryId, setCategoryId] = useState<string | null>(null);
  const setType = useSubmit(async () => { await server.put('/api/items/type', { itemIds: ids, categoryId }); await done(); });
  const finish = useSubmit(async () => { await server.put('/api/items/complete', { itemIds: ids, isComplete: true }); await done(); });
  return (
    <View style={styles.panel}>
      {isPicking ? (
        <>
          <TypePicker lists={lists} reloadLists={reloadLists} chosen={categoryId} onChange={setCategoryId} />
          <Problem>{setType.problem}</Problem>
          <View style={styles.actions}>
            <Button label={`Set for ${countItems(ids.length)}`} onPress={setType.submit} disabled={!categoryId || setType.busy} />
            <Button quiet label="Cancel" onPress={() => setIsPicking(false)} />
          </View>
        </>
      ) : (
        <>
          <Text role="status" style={{ color: t.text, fontSize: 16 }}>{countItems(ids.length)} selected</Text>
          <Problem>{finish.problem}</Problem>
          <View style={styles.actions}>
            <Button label="Set type" onPress={() => setIsPicking(true)} />
            <Button quiet label="Mark as finished" onPress={finish.submit} disabled={finish.busy} />
            <Button quiet label="Clear" onPress={clear} />
          </View>
        </>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  panel: { gap: 14, width: '100%', maxWidth: 680, alignSelf: 'center' },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
});
