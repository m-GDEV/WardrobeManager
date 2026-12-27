import { useState } from 'react';
import { View } from 'react-native';
import { newRows, rowsOf } from '@/outfits';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { Button, Field, Problem, useSubmit } from './form';
import { OutfitRows } from './outfitRows';

type Props = {
  closet: ItemSummary[];
  lists: AllLists;
  /** The items it has now. Without them, it starts a new outfit. */
  before?: ItemSummary[];
  /** A new outfit starts with this one. */
  first?: ItemSummary;
  /** Leave it out for an outfit that has no name, such as one for a single day. */
  name?: string;
  saveLabel?: string;
  save: (itemIds: string[], name: string | null) => Promise<void>;
};

export function OutfitForm({ closet, lists, before, first, name: startName, saveLabel = 'Save outfit', save }: Props) {
  const [rows, setRows] = useState(() => (before ? rowsOf(before, lists) : newRows(closet, lists, first)));
  const [name, setName] = useState(startName ?? '');
  const { busy, problem, submit } = useSubmit(() => save(rows.map(({ itemId }) => itemId), name.trim() || null));
  return (
    <View style={{ gap: 24, maxWidth: 560, width: '100%' }}>
      <OutfitRows closet={closet} lists={lists} before={before ?? []} rows={rows} onChange={setRows} />
      {startName !== undefined && <Field label="Name" hint="You can leave this empty." value={name} onChangeText={setName} maxLength={100} />}
      <Problem>{problem}</Problem>
      <Button label={saveLabel} onPress={submit} disabled={busy || rows.length === 0} />
    </View>
  );
}
