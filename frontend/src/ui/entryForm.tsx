import { Pressable, StyleSheet, View } from 'react-native';
import { pathOf, type Entry, type ListKind } from '@/lists';
import type { ClothingGroup, Created } from '@/server/api/types.gen';
import { zAddCategoryRequest, zSaveColourRequest, zSaveSeasonRequest, zSaveSizeRequest } from '@/server/api/zod.gen';
import { server } from '@/server/session';
import { Button, Field, Problem } from './form';
import { useTheme } from './theme';
import { useForm } from './useForm';

const rules = { types: zAddCategoryRequest, colours: zSaveColourRequest, seasons: zSaveSeasonRequest, sizes: zSaveSizeRequest };

const isHex = (text: string) => /^#[0-9a-f]{6}$/i.test(text);

// Typing a colour code is slow on a phone, so these are one tap away.
const examples = [
  '#1c1b1b', '#5a5a5a', '#b5b5b5', '#f7f7f4', '#fff3dc', '#d8c3a0', '#a9825a', '#6b4630', '#1f2a44', '#2f5fa8', '#9dc3e6', '#2e8b8b',
  '#3d7a46', '#9bbf85', '#6b6b3a', '#e8c547', '#dd7a2f', '#e8836b', '#b3262e', '#6b1f2e', '#e6a1b3', '#c2478f', '#6f4a8e', '#bda7d6',
];

type Props = {
  kind: ListKind;
  entry?: Entry;
  group?: ClothingGroup;
  /** Gets the id and name when it's a new one. */
  done: (id?: string, name?: string) => Promise<void>;
  cancel: () => void;
  /** Sits below the buttons of an entry that exists. */
  remove?: () => void;
};

/** Adds or changes a type, colour, season or size. */
export function EntryForm({ kind, entry, group, done, cancel, remove }: Props) {
  const t = useTheme();
  const { field, submit, busy, problem } = useForm(rules[kind], {
    name: entry?.name ?? '',
    ...(kind === 'colours' && { hex: entry?.hex ?? '#' }),
    ...(kind === 'types' && { group: entry?.group ?? group ?? '' }),
  } as Record<string, string>, async (values) => {
    if (entry) {
      await server.put(`${pathOf(kind)}/${entry.id}`, values);
      await done();
    } else {
      const added: Created = await (await server.post(pathOf(kind), values)).json();
      await done(added.id, values.name!.trim());
    }
  });
  const hex = kind === 'colours' ? field('hex') : undefined;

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
          <Field
            label="Colour code"
            hint="Such as #1f2a44"
            {...hex}
            autoCapitalize="none"
            autoCorrect={false}
            onSubmitEditing={submit}
            beside={<View testID="preview" style={[styles.preview, { borderColor: t.fieldLine, backgroundColor: isHex(hex.value) ? hex.value : 'transparent' }]} />}
          />
        </>
      )}
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Saving' : entry ? 'Save' : 'Add'} onPress={submit} disabled={busy} />
      {remove && <Button quiet label="Delete" onPress={remove} />}
      <Button quiet label="Cancel" onPress={cancel} />
    </View>
  );
}

const styles = StyleSheet.create({
  form: { gap: 14, borderLeftWidth: 2, paddingLeft: 16, paddingVertical: 8 },
  examples: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  example: { width: 40, height: 40 },
  preview: { width: 50, alignSelf: 'stretch', borderWidth: 1 },
});
