import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { Text, View } from 'react-native';
import { filterItems, noFilters } from '@/filters';
import { countItems } from '@/lists';
import { server } from '@/server/session';
import { useCloset } from '@/server/useCloset';
import { FilterBar } from '@/ui/filterBar';
import { Button, Problem, useSubmit } from '@/ui/form';
import { useColumns } from '@/ui/itemGrid';
import { ItemPicture } from '@/ui/itemPicture';
import { Screen } from '@/ui/screen';
import { SelectGrid } from '@/ui/selectGrid';
import { Failed } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** Choose one or more items that go well with this one. All of them together are one combination. */
export default function ChooseMatches() {
  const t = useTheme();
  const router = useRouter();
  const { id } = useLocalSearchParams<{ id: string }>();
  const { size } = useColumns(true);
  const { closet, lists, problem, load } = useCloset();
  const [filters, setFilters] = useState(noFilters);
  const [chosen, setChosen] = useState<string[]>([]);
  const save = useSubmit(async () => { await server.post('/api/combinations', { itemIds: [id, ...chosen] }); router.dismissTo(`/item/${id}`); });
  const item = closet?.find((other) => other.id === id);
  const others = closet?.filter((other) => other.id !== id) ?? [];
  const found = lists ? filterItems(others, lists, filters) : [];

  return (
    <Screen
      title="Goes well with"
      back={`/item/${id}`}
      footer={chosen.length > 0 && (
        <View style={{ gap: 10, maxWidth: 680, width: '100%', alignSelf: 'center' }}>
          <Problem>{save.problem}</Problem>
          <Button label={`Save ${countItems(chosen.length)}`} onPress={save.submit} disabled={save.busy} />
        </View>
      )}>
      {!!problem && <Failed message={problem} retry={load} />}
      {closet && lists && (
        <>
          <View style={{ flexDirection: 'row', gap: 16, alignItems: 'center' }}>
            {item && <ItemPicture item={item} width={72} />}
            <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24, flex: 1 }}>Choose what you like to wear with this. Shuffle then picks them together more often.</Text>
          </View>
          <FilterBar items={others} lists={lists} found={found.length} filters={filters} onChange={setFilters} />
          <SelectGrid label="Clothes" items={found} size={size} chosen={chosen} onToggle={(other) => setChosen((now) => (now.includes(other) ? now.filter((one) => one !== other) : [...now, other]))} />
        </>
      )}
    </Screen>
  );
}
