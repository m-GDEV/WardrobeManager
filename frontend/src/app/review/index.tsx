import { useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { countItems } from '@/lists';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { Choices, pickWithSpace } from '@/ui/choices';
import { Button, Problem, useSubmit } from '@/ui/form';
import { GAP, useColumns } from '@/ui/itemGrid';
import { TypePicker } from '@/ui/itemForm';
import { Photo } from '@/ui/photo';
import { Screen } from '@/ui/screen';
import { Empty, Failed, PhotoPlaceholders, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** Unfinished items. Several can get their type at once, and then each one gets its other details. */
export default function Review() {
  const t = useTheme();
  const router = useRouter();
  const { columns, size } = useColumns(true);
  const { data: all, problem, load } = useLoad<ItemSummary[]>('/api/items');
  const { data: lists } = useLoad<AllLists>('/api/lists');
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
      bar={!!problem && !!items && <ProblemBar message={problem} retry={load} />}
      footer={chosen.length > 0 && !!lists && <SelectionPanel ids={chosen} lists={lists} done={done} clear={() => setSelected([])} />}>
      {!items && !!problem && <Failed message={problem} retry={load} />}
      {!items && !problem && <PhotoPlaceholders columns={columns} size={size} gap={GAP} />}
      {items?.length === 0 && <Empty drawing="hanger" title="All done" text="Every item has its details." action={{ label: 'Open your closet', href: '/closet' }} />}
      {!!items?.length && shown && (
        <>
          <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24 }}>Select clothes of the same kind to set their type together. Then go through the rest one by one.</Text>
          {withoutType.length > 0 && withoutType.length < items.length && (
            <Choices
              label="Which items"
              options={[{ id: 'noType', label: `No type yet (${withoutType.length})` }, { id: 'all', label: `All (${items.length})` }]}
              chosen={[wanted]}
              onChange={([next]) => { if (next) { setWanted(next); setSelected([]); } }}
            />
          )}
          <Button label={`Go through ${countItems(items.length)}`} onPress={() => router.push('/review/details')} />
          <View role="group" aria-label="Unfinished clothes" style={styles.grid} {...pickWithSpace}>
            {shown.map((item, i) => {
              const isSelected = chosen.includes(item.id);
              const type = lists?.categories.find((category) => category.id === item.categoryId)?.name;
              return (
                <Pressable key={item.id} role="checkbox" aria-checked={isSelected} aria-label={item.name ?? `Item ${i + 1}${type ? `, ${type}` : ''}`} onPress={() => toggle(item.id)} style={{ gap: 6 }}>
                  <View style={{ borderWidth: 4, borderColor: isSelected ? t.accent : 'transparent' }}>
                    <Photo id={item.photoId} size="small" width={size - 8} label="" cutOut={item.background === 'done'} />
                    {isSelected && <Text style={[styles.check, { backgroundColor: t.accent, color: t.onAccent }]}>✓</Text>}
                  </View>
                  {!!type && <Text numberOfLines={1} style={{ color: t.quiet, fontSize: 14, width: size }}>{type}</Text>}
                </Pressable>
              );
            })}
          </View>
        </>
      )}
    </Screen>
  );
}

function SelectionPanel({ ids, lists, done, clear }: { ids: string[]; lists: AllLists; done: () => Promise<void>; clear: () => void }) {
  const t = useTheme();
  const [isPicking, setIsPicking] = useState(false);
  const [categoryId, setCategoryId] = useState<string | null>(null);
  const setType = useSubmit(async () => { await server.put('/api/items/type', { itemIds: ids, categoryId }); await done(); });
  const finish = useSubmit(async () => { await server.put('/api/items/complete', { itemIds: ids, isComplete: true }); await done(); });
  return (
    <View style={styles.panel}>
      {isPicking ? (
        <>
          <TypePicker lists={lists} chosen={categoryId} onChange={setCategoryId} />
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
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: GAP },
  check: { position: 'absolute', top: 0, right: 0, width: 32, height: 32, lineHeight: 32, textAlign: 'center', fontSize: 18 },
  panel: { gap: 14, width: '100%', maxWidth: 680, alignSelf: 'center' },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
});
