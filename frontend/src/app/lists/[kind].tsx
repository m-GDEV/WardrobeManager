import { Redirect, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { countItems, entriesOf, groupNames, groups, listKinds, listTitles, pathOf, type Entry, type ListKind } from '@/lists';
import type { AllLists, ClothingGroup } from '@/server/api/types.gen';
import { zAddCategoryRequest, zSaveColourRequest, zSaveSeasonRequest } from '@/server/api/zod.gen';
import { server } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { Choices, Dot } from '@/ui/choices';
import { Button, Field, Problem, useSubmit } from '@/ui/form';
import { Screen } from '@/ui/screen';
import { Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';
import { useForm } from '@/ui/useForm';

const one: Record<ListKind, string> = { types: 'type', colours: 'colour', seasons: 'season' };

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
        ? <EntryForm key={entry.id} kind={kind} entry={entry} others={entries.filter((other) => other.id !== entry.id)} done={done} cancel={() => setOpen('')} />
        : <Row key={entry.id} entry={entry} change={() => setOpen(entry.id)} />))}
      {open === addTo
        ? <EntryForm kind={kind} group={group} others={[]} done={done} cancel={() => setOpen('')} />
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
        {entry.itemCount > 0 && <Text style={{ color: t.quiet, fontSize: 14 }}>{countItems(entry.itemCount)}</Text>}
      </View>
      <Pressable role="button" aria-label={`Change ${entry.name}`} onPress={change} style={styles.change}>
        <Text style={{ color: t.accent, fontSize: 15 }}>Change</Text>
      </Pressable>
    </View>
  );
}

const rules = { types: zAddCategoryRequest, colours: zSaveColourRequest, seasons: zSaveSeasonRequest };

// Typing a colour code is slow on a phone, so these are one tap away.
const examples = [
  '#1c1b1b', '#5a5a5a', '#b5b5b5', '#f7f7f4', '#fff3dc', '#d8c3a0', '#a9825a', '#6b4630', '#1f2a44', '#2f5fa8', '#9dc3e6', '#2e8b8b',
  '#3d7a46', '#9bbf85', '#6b6b3a', '#e8c547', '#dd7a2f', '#e8836b', '#b3262e', '#6b1f2e', '#e6a1b3', '#c2478f', '#6f4a8e', '#bda7d6',
];

type FormProps = { kind: ListKind; entry?: Entry; group?: ClothingGroup; others: Entry[]; done: () => Promise<void>; cancel: () => void };

function EntryForm({ kind, entry, group, others, done, cancel }: FormProps) {
  const t = useTheme();
  const [isDeleting, setIsDeleting] = useState(false);
  const { field, submit, busy, problem } = useForm(rules[kind], {
    name: entry?.name ?? '',
    ...(kind === 'colours' && { hex: entry?.hex ?? '#' }),
    ...(kind === 'types' && { group: entry?.group ?? group ?? '' }),
  } as Record<string, string>, async (values) => {
    if (entry) await server.put(`${pathOf(kind)}/${entry.id}`, values);
    else await server.post(pathOf(kind), values);
    await done();
  });
  const hex = kind === 'colours' ? field('hex') : undefined;

  if (entry && isDeleting) return <DeleteForm kind={kind} entry={entry} others={others} done={done} cancel={() => setIsDeleting(false)} />;
  return (
    <View style={[styles.form, { borderColor: t.accent }]}>
      <Field autoFocus label="Name" {...field('name')} onSubmitEditing={submit} />
      {hex && (
        <>
          <View role="group" aria-label="Pick a colour" style={styles.examples}>
            {examples.map((example) => (
              <Pressable
                key={example}
                role="button"
                aria-label={example}
                aria-pressed={hex.value === example}
                onPress={() => hex.onChangeText(example)}
                style={[styles.example, { backgroundColor: example, borderColor: hex.value === example ? t.accent : t.fieldLine, borderWidth: hex.value === example ? 3 : 1 }]}
              />
            ))}
          </View>
          <Field label="Colour code" hint="Such as #1f2a44" {...hex} autoCapitalize="none" autoCorrect={false} onSubmitEditing={submit} />
        </>
      )}
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Saving' : 'Save'} onPress={submit} disabled={busy} />
      {entry && !entry.isDefaultForGroup && <Button quiet label="Delete" onPress={() => setIsDeleting(true)} />}
      <Button quiet label="Cancel" onPress={cancel} />
    </View>
  );
}

function DeleteForm({ kind, entry, others, done, cancel }: { kind: ListKind; entry: Entry; others: Entry[]; done: () => Promise<void>; cancel: () => void }) {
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
  examples: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  example: { width: 40, height: 40 },
  // Read out, so that eleven buttons don't all sound the same.
  hidden: { position: 'absolute', width: 1, height: 1, overflow: 'hidden' },
});
