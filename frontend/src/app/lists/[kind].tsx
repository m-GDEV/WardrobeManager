import { Redirect, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { countItems, entriesOf, groupNames, groups, listKinds, listTitles, pathOf, type Entry, type ListKind } from '@/lists';
import type { AllLists, ClothingGroup } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { Choices, Dot } from '@/ui/choices';
import { EntryForm } from '@/ui/entryForm';
import { Button, Problem, useSubmit } from '@/ui/form';
import { Screen } from '@/ui/screen';
import { Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

const one: Record<ListKind, string> = { types: 'type', colours: 'colour', seasons: 'season', sizes: 'size' };

export default function List() {
  const { kind: asked } = useLocalSearchParams<{ kind: string }>();
  const kind = listKinds.find((known) => known === asked);
  return kind ? <ListOf kind={kind} /> : <Redirect href="/settings" />;
}

function ListOf({ kind }: { kind: ListKind }) {
  const t = useTheme();
  const { data: lists, problem, load } = useLoad<AllLists>('/api/lists');
  // Holds an id, or the group a new type goes in, or "new".
  const [open, setOpen] = useState('');
  const entries = lists ? entriesOf(lists, kind) : [];
  const done = async () => { await load(); setOpen(''); };

  const rows = (some: Entry[], addTo: string, group?: ClothingGroup) => (
    <>
      {some.map((entry) => (open === entry.id
        ? <ChangeEntry key={entry.id} kind={kind} entry={entry} others={entries.filter((other) => other.id !== entry.id)} done={done} cancel={() => setOpen('')} />
        : <Row key={entry.id} entry={entry} change={() => setOpen(entry.id)} />))}
      {open === addTo
        ? <EntryForm kind={kind} group={group} done={done} cancel={() => setOpen('')} />
        : (
          <Pressable role="button" onPress={() => setOpen(addTo)} style={styles.add}>
            <Text style={{ color: t.accent, fontSize: 16 }}>Add a {one[kind]}{group ? <Text style={styles.hidden}> to {groupNames[group]}</Text> : null}</Text>
          </Pressable>
        )}
    </>
  );

  return (
    <Screen title={listTitles[kind]} back="/settings" bar={!!problem && !!lists && <ProblemBar message={problem} retry={load} />}>
      {!lists && !!problem && <Failed message={problem} retry={load} />}
      {lists && (
        <View style={styles.column}>
          {kind !== 'types' ? rows(entries, 'new') : groups.map((group) => (
            <View key={group} style={styles.group}>
              <Text role="heading" aria-level={2} style={{ color: t.text, fontSize: 19, fontWeight: '600' }}>{groupNames[group]}</Text>
              {rows(entries.filter((entry) => entry.group === group), group, group)}
            </View>
          ))}
        </View>
      )}
    </Screen>
  );
}

function Row({ entry, change }: { entry: Entry; change: () => void }) {
  const t = useTheme();
  return (
    <View style={[styles.row, { borderColor: t.line }]}>
      {entry.hex && <Dot hex={entry.hex} size={26} />}
      <View style={{ flex: 1, gap: 2 }}>
        <Text style={{ color: t.text, fontSize: 16 }}>{entry.name}</Text>
        {entry.isDefaultForGroup && <Text style={{ color: t.quiet, fontSize: 14 }}>For when you {"don't"} pick an exact type</Text>}
        {entry.itemCount > 0 && <Text style={{ color: t.quiet, fontSize: 14 }}>{countItems(entry.itemCount)}</Text>}
      </View>
      <Pressable role="button" aria-label={`Change ${entry.name}`} onPress={change} style={styles.change}>
        <Text style={{ color: t.accent, fontSize: 15 }}>Change</Text>
      </Pressable>
    </View>
  );
}

type ChangeProps = { kind: ListKind; entry: Entry; others: Entry[]; done: () => Promise<void>; cancel: () => void };

function ChangeEntry({ kind, entry, others, done, cancel }: ChangeProps) {
  const [isDeleting, setIsDeleting] = useState(false);
  if (isDeleting) return <DeleteForm kind={kind} entry={entry} others={others} done={done} cancel={() => setIsDeleting(false)} />;
  return <EntryForm kind={kind} entry={entry} done={done} cancel={cancel} remove={entry.isDefaultForGroup ? undefined : () => setIsDeleting(true)} />;
}

function DeleteForm({ kind, entry, others, done, cancel }: ChangeProps) {
  const t = useTheme();
  const [replacement, setReplacement] = useState<string[]>([]);
  const { busy, problem, submit } = useSubmit(async () => {
    await server.remove(`${pathOf(kind)}/${entry.id}${replacement[0] ? `?replacementId=${replacement[0]}` : ''}`);
    await done();
  });
  const fallback = others.find((other) => other.group === entry.group && other.isDefaultForGroup);
  // The most likely replacements are of the same kind of clothing.
  const options = others.filter((other) => other.group === entry.group && other !== fallback);
  return (
    <View style={[styles.form, { borderColor: t.accent }]}>
      <Text style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>
        {entry.itemCount === 0 ? `Delete ${entry.name}? Nothing uses it.` : `Delete ${entry.name}? ${countItems(entry.itemCount)} ${entry.itemCount === 1 ? 'uses' : 'use'} it. Choose what to use instead, or leave this empty${fallback && kind === 'types' ? ` for "${fallback.name}"` : ` to only remove it`}.`}
      </Text>
      {entry.itemCount > 0 && <Choices optional label="Replacement" options={options.map(({ id, name, hex }) => ({ id, label: name, hex }))} chosen={replacement} onChange={setReplacement} />}
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Deleting' : `Delete ${entry.name}`} onPress={submit} disabled={busy} />
      <Button quiet label="Keep it" onPress={cancel} />
    </View>
  );
}

const styles = StyleSheet.create({
  column: { gap: 14, maxWidth: 520, width: '100%' },
  group: { gap: 12, marginBottom: 20 },
  row: { flexDirection: 'row', alignItems: 'center', gap: 14, borderBottomWidth: 1, minHeight: 52 },
  change: { padding: 14, marginRight: -14 },
  add: { paddingVertical: 12, alignSelf: 'flex-start' },
  form: { gap: 14, borderLeftWidth: 2, paddingLeft: 16, paddingVertical: 8 },
  // Read out, so that eleven buttons don't all sound the same.
  hidden: { position: 'absolute', width: 1, height: 1, overflow: 'hidden' },
});
