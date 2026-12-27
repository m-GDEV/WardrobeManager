import { useState } from 'react';
import { View } from 'react-native';
import { rowsOf, newRows } from '@/outfits';
import type { AllLists, ItemSummary, OutfitDetails } from '@/server/api/types.gen';
import { Button, Field, Problem, useSubmit } from './form';
import { OutfitRows } from './outfitRows';

type Props = { closet: ItemSummary[]; lists: AllLists; outfit?: OutfitDetails; first?: ItemSummary; save: (outfit: { name: string | null; itemIds: string[] }) => Promise<void> };

export function OutfitForm({ closet, lists, outfit, first, save }: Props) {
  const [rows, setRows] = useState(() => (outfit ? rowsOf(outfit.items, lists) : newRows(closet, lists, first)));
  const [name, setName] = useState(outfit?.name ?? '');
  const { busy, problem, submit } = useSubmit(() => save({ name: name.trim() || null, itemIds: rows.map(({ itemId }) => itemId) }));
  return (
    <View style={{ gap: 24, maxWidth: 560, width: '100%' }}>
      <OutfitRows closet={closet} lists={lists} before={outfit?.items ?? []} rows={rows} onChange={setRows} />
      <Field label="Name" hint="You can leave this empty." value={name} onChangeText={setName} maxLength={100} />
      <Problem>{problem}</Problem>
      <Button label="Save outfit" onPress={submit} disabled={busy || rows.length === 0} />
    </View>
  );
}
