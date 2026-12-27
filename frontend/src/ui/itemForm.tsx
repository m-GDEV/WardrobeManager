import { StyleSheet, Text, View } from 'react-native';
import { groupNames, groups } from '@/lists';
import type { AllLists, ClothingGroup, ItemDetails, UpdateItemRequest } from '@/server/api/types.gen';
import { zUpdateItemRequest } from '@/server/api/zod.gen';
import { server } from '@/server/session';
import { Choices } from './choices';
import { Button, Field, Problem } from './form';
import { useTheme } from './theme';
import { useForm } from './useForm';

type Props = {
  item: ItemDetails;
  lists: AllLists;
  saved: () => void;
  saveLabel?: string;
  cancel: { label: string; onPress: () => void };
  /** Sits between the two buttons. */
  extra?: { label: string; onPress: () => void };
};

/** All details of an item. None of them has to be filled in. */
export function ItemForm({ item, lists, saved, saveLabel = 'Save', cancel, extra }: Props) {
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
  return (
    <View style={styles.form}>
      <TypePicker lists={lists} chosen={values.categoryId} onChange={(id) => change('categoryId', id)} />
      <Problem>{problemWith('categoryId') ?? ''}</Problem>
      <Section title="Colours">
        <Choices many label="Colours" options={lists.colours.map(({ id, name, hex }) => ({ id, label: name, hex }))} chosen={values.colourIds} onChange={(ids) => change('colourIds', ids)} />
      </Section>
      <Problem>{problemWith('colourIds') ?? ''}</Problem>
      <Section title="Seasons">
        <Choices many label="Seasons" options={lists.seasons.map(({ id, name }) => ({ id, label: name }))} chosen={values.seasonIds} onChange={(ids) => change('seasonIds', ids)} />
      </Section>
      <Problem>{problemWith('seasonIds') ?? ''}</Problem>
      <Field label="Name" {...field('name')} />
      <Field label="Size" {...field('size')} autoCapitalize="characters" />
      <Field label="Notes" {...field('notes')} multiline />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Saving' : saveLabel} onPress={submit} disabled={busy} />
      {extra && <Button quiet label={extra.label} onPress={extra.onPress} disabled={busy} />}
      <Button quiet label={cancel.label} onPress={cancel.onPress} disabled={busy} />
    </View>
  );
}

/** First the group, then the type. Stopping at the group is fine too: that picks its unspecified type. */
export function TypePicker({ lists, chosen, onChange }: { lists: AllLists; chosen: string | null; onChange: (id: string | null) => void }) {
  const category = lists.categories.find(({ id }) => id === chosen);
  const pickGroup = ([group]: ClothingGroup[]) =>
    onChange(lists.categories.find((other) => other.group === group && other.isDefaultForGroup)?.id ?? null);
  const types = lists.categories.filter(({ group, isDefaultForGroup }) => group === category?.group && !isDefaultForGroup);
  return (
    <>
      <Section title="Type">
        <Choices optional label="Kind of clothing" options={groups.map((id) => ({ id, label: groupNames[id] }))} chosen={category ? [category.group] : []} onChange={pickGroup} />
      </Section>
      {category && types.length > 0 && (
        <Section title={`Which of the ${groupNames[category.group].toLowerCase()}?`}>
          <Choices optional label="Type" options={types.map(({ id, name }) => ({ id, label: name }))} chosen={[category.id]} onChange={([id]) => (id ? onChange(id) : pickGroup([category.group]))} />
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

const styles = StyleSheet.create({ form: { gap: 22, maxWidth: 560, width: '100%' } });
