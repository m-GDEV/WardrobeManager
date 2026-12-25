import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { groupNames, groups, type ListKind } from '@/lists';
import type { AllLists, ClothingGroup, ItemDetails, SuggestedColours, UpdateItemRequest } from '@/server/api/types.gen';
import { zUpdateItemRequest } from '@/server/api/zod.gen';
import { server } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { Choices, Dot } from './choices';
import { EntryForm } from './entryForm';
import { Button, Field, Problem } from './form';
import { useTheme } from './theme';
import { useForm } from './useForm';

type Props = {
  item: ItemDetails;
  lists: AllLists;
  /** Gets the lists again, after the user added something to one. */
  reloadLists: () => Promise<void>;
  saved: () => void;
  saveLabel?: string;
  cancel: { label: string; onPress: () => void };
  /** Sits between the two buttons. */
  extra?: { label: string; onPress: () => void };
  /** Only what decides which clothes it goes with. */
  isShort?: boolean;
};

/** All details of an item. None of them has to be filled in. */
export function ItemForm({ item, lists, reloadLists, saved, saveLabel = 'Save', cancel, extra, isShort }: Props) {
  const { field, values, change, problemWith, submit, busy, problem } = useForm(zUpdateItemRequest, {
    name: item.name ?? '',
    categoryId: item.categoryId,
    size: item.size ?? '',
    notes: item.notes ?? '',
    colourIds: item.colourIds,
    seasonIds: item.seasonIds,
  }, async (details: UpdateItemRequest) => {
    await server.put(`/api/items/${item.id}`, details);
    saved();
  });
  const [adding, setAdding] = useState<ListKind>();
  /** The plus at the end of a list, and the form it opens. What gets added is chosen right away. */
  const plus = (kind: ListKind, name: string) => ({ label: `Add a ${name}`, onPress: () => setAdding(kind) });
  const formFor = (kind: ListKind, choose: (id: string, name: string) => void) => adding === kind && (
    <EntryForm kind={kind} cancel={() => setAdding(undefined)} done={async (id, name) => { await reloadLists(); if (id && name) choose(id, name); setAdding(undefined); }} />
  );
  return (
    <View style={styles.form}>
      <TypePicker lists={lists} reloadLists={reloadLists} chosen={values.categoryId} onChange={(id) => change('categoryId', id)} />
      <Problem>{problemWith('categoryId') ?? ''}</Problem>
      <Section title="Colours">
        {item.colourIds.length === 0 && <ColourSuggestion photoId={item.photos[0]!.id} lists={lists} chosen={values.colourIds} accept={(ids) => change('colourIds', ids)} />}
        <Choices many label="Colours" options={lists.colours.map(({ id, name, hex }) => ({ id, label: name, hex }))} chosen={values.colourIds} onChange={(ids) => change('colourIds', ids)} add={plus('colours', 'colour')} />
        {formFor('colours', (id) => change('colourIds', [...values.colourIds, id]))}
      </Section>
      <Problem>{problemWith('colourIds') ?? ''}</Problem>
      {!isShort && (
        <>
          <Section title="Seasons">
            <Choices many label="Seasons" options={lists.seasons.map(({ id, name }) => ({ id, label: name }))} chosen={values.seasonIds} onChange={(ids) => change('seasonIds', ids)} add={plus('seasons', 'season')} />
            {formFor('seasons', (id) => change('seasonIds', [...values.seasonIds, id]))}
          </Section>
          <Problem>{problemWith('seasonIds') ?? ''}</Problem>
          <Section title="Size">
            <Choices optional label="Size" options={lists.sizes.map(({ name }) => ({ id: name, label: name }))} chosen={[values.size]} onChange={([size]) => change('size', size ?? '')} add={plus('sizes', 'size')} />
            {formFor('sizes', (_, name) => change('size', name))}
          </Section>
          <Problem>{problemWith('size') ?? ''}</Problem>
          <Field label="Notes" {...field('notes')} multiline />
          <Field label="Name" hint="Without a name, the type shows instead." {...field('name')} />
        </>
      )}
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Saving' : saveLabel} onPress={submit} disabled={busy} />
      {extra && <Button quiet label={extra.label} onPress={extra.onPress} disabled={busy} />}
      <Button quiet label={cancel.label} onPress={cancel.onPress} disabled={busy} />
    </View>
  );
}

/** A guess from the photo. It only counts once the user accepts it, and disappears when they choose something else. */
function ColourSuggestion({ photoId, lists, chosen, accept }: { photoId: string; lists: AllLists; chosen: string[]; accept: (ids: string[]) => void }) {
  const t = useTheme();
  // Without an answer there is simply no suggestion. The user can choose anyway.
  const { data } = useLoad<SuggestedColours>(`/api/photos/${photoId}/colours`);
  const colours = (data?.colourIds ?? []).flatMap((id) => lists.colours.filter((colour) => colour.id === id));
  if (colours.length === 0 || chosen.length > 0) return null;
  const names = colours.map(({ name }) => name).join(', ');
  return (
    <Pressable role="button" aria-label={`Use ${names}`} onPress={() => accept(colours.map(({ id }) => id))} style={[styles.suggestion, { borderColor: t.accent }]}>
      {colours.map(({ id, hex }) => <Dot key={id} hex={hex} />)}
      <Text style={{ color: t.text, fontSize: 15, flex: 1 }}>From the photo: {names}</Text>
      <Text style={{ color: t.accent, fontSize: 15 }}>Use</Text>
    </Pressable>
  );
}

/** First the group, then the type. Stopping at the group is fine too: that picks its default type. */
export function TypePicker({ lists, reloadLists, chosen, onChange }: { lists: AllLists; reloadLists: () => Promise<void>; chosen: string | null; onChange: (id: string | null) => void }) {
  const [isAdding, setIsAdding] = useState(false);
  const category = lists.categories.find(({ id }) => id === chosen);
  const pickGroup = ([group]: ClothingGroup[]) =>
    onChange(lists.categories.find((other) => other.group === group && other.isDefaultForGroup)?.id ?? null);
  const types = lists.categories.filter(({ group, isDefaultForGroup }) => group === category?.group && !isDefaultForGroup);
  return (
    <>
      <Section title="Type">
        <Choices optional label="Kind of clothing" options={groups.map((id) => ({ id, label: groupNames[id] }))} chosen={category ? [category.group] : []} onChange={pickGroup} />
      </Section>
      {category && (
        <Section title={`Which of the ${groupNames[category.group].toLowerCase()}?`}>
          <Choices optional label="Type" options={types.map(({ id, name }) => ({ id, label: name }))} chosen={[category.id]} onChange={([id]) => (id ? onChange(id) : pickGroup([category.group]))} add={{ label: 'Add a type', onPress: () => setIsAdding(true) }} />
          {isAdding && (
            <EntryForm key={category.group} kind="types" group={category.group} cancel={() => setIsAdding(false)} done={async (id) => { await reloadLists(); if (id) onChange(id); setIsAdding(false); }} />
          )}
        </Section>
      )}
    </>
  );
}

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  const t = useTheme();
  return (
    <View style={{ gap: 10 }}>
      <Text role="heading" aria-level={2} style={{ color: t.text, fontSize: 17, fontWeight: '600' }}>{title}</Text>
      {children}
    </View>
  );
}

const styles = StyleSheet.create({
  form: { gap: 22, maxWidth: 560, width: '100%' },
  suggestion: { flexDirection: 'row', alignItems: 'center', gap: 8, borderWidth: 1, borderStyle: 'dashed', paddingHorizontal: 14, paddingVertical: 12 },
});
