import { useState, type ReactNode } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { groupItems, isFiltering, noFilters, sorts, type Filters, type Sort } from '@/filters';
import { countItems, groupNames } from '@/lists';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { store } from '@/server/store';
import { Choices, pickWithSpace, Switch } from './choices';
import { Icon } from './drawings';
import { useTheme } from './theme';

const sortNames: Record<Sort, string> = { newest: 'Newest', oldest: 'Oldest', name: 'Name', type: 'Type' };

/** The filters from last time, remembered on this device. */
export function readFilters(name: string): Partial<Filters> {
  try {
    return JSON.parse(store.get(`filters-${name}`) ?? '{}') as Partial<Filters>;
  } catch {
    return {};
  }
}
export const keepFilters = (name: string, filters: Filters) => store.set(`filters-${name}`, JSON.stringify({ ...filters, text: '' }));

type Props = { items: ItemSummary[]; lists: AllLists; found: number; filters: Filters; onChange: (filters: Filters) => void; /** The rows of an outfit already decide the kind, and keep their own order. */ forOutfit?: boolean; /** Sits on the right, above the clothes. */ children?: ReactNode };

/** Types and colours are always one tap away. The rest is behind a button. It only offers what the closet has. */
export function FilterBar({ items, lists, found, filters, onChange, forOutfit = false, children }: Props) {
  const t = useTheme();
  const [isOpen, setIsOpen] = useState(false);
  const change = (some: Partial<Filters>) => onChange({ ...filters, ...some });
  const used = (key: 'colourIds' | 'seasonIds') => new Set(items.flatMap((item) => item[key]));
  const usedColours = used('colourIds');
  const colours = lists.colours.filter(({ id }) => usedColours.has(id) || filters.colourIds.includes(id));
  const groups = groupItems(items, lists).flatMap(({ group }) => (group ? [group] : []));
  const usedTypes = new Set(items.map((item) => item.categoryId));
  const types = lists.categories.filter(({ id, group }) => group === filters.group && usedTypes.has(id));
  const hidden = filters.seasonIds.length + Number(filters.onlyFavourites);
  const toggle = (ids: string[], id: string) => (ids.includes(id) ? ids.filter((other) => other !== id) : [...ids, id]);

  return (
    <View style={{ gap: 14 }}>
      <View style={[styles.row, { maxWidth: 560 }]}>
        <View style={[styles.search, { backgroundColor: t.field, borderColor: t.fieldLine }]}>
          <Icon name="search" colour={t.quiet} />
          <TextInput
            aria-label="Search"
            placeholder="Search"
            placeholderTextColor={t.quiet}
            value={filters.text}
            onChangeText={(text) => change({ text })}
            maxLength={100}
            style={[styles.input, { color: t.text }]}
          />
        </View>
        <Pressable role="button" aria-expanded={isOpen} onPress={() => setIsOpen(!isOpen)} style={[styles.more, { borderColor: isOpen || hidden > 0 ? t.accent : t.fieldLine }]}>
          <Text style={{ color: isOpen || hidden > 0 ? t.accent : t.text, fontSize: 15 }}>{`${forOutfit ? 'More filters' : 'Sort & filter'}${hidden > 0 ? ` (${hidden})` : ''}`}</Text>
        </Pressable>
      </View>

      {!forOutfit && groups.length > 0 && (
        <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.sideways} contentContainerStyle={styles.sidewaysContent}>
          <Choices inOneRow optional label="Kind of clothing" options={groups.map((id) => ({ id, label: groupNames[id] }))} chosen={filters.group ? [filters.group] : []} onChange={([group]) => change({ group, categoryIds: [] })} />
        </ScrollView>
      )}
      {types.length > 1 && (
        <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.sideways} contentContainerStyle={styles.sidewaysContent}>
          <Choices inOneRow many label="Type" options={types.map(({ id, name }) => ({ id, label: name }))} chosen={filters.categoryIds} onChange={(categoryIds) => change({ categoryIds })} />
        </ScrollView>
      )}
      {colours.length > 0 && (
        <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.sideways} contentContainerStyle={styles.sidewaysContent}>
          <View role="group" aria-label="Colours" style={{ flexDirection: 'row', gap: 6 }} {...pickWithSpace}>
            {colours.map(({ id, name, hex }) => {
              const isChosen = filters.colourIds.includes(id);
              return (
                <Pressable key={id} role="checkbox" aria-checked={isChosen} aria-label={name} onPress={() => change({ colourIds: toggle(filters.colourIds, id) })} style={[styles.colour, { borderColor: isChosen ? t.accent : 'transparent' }]}>
                  <View style={{ flex: 1, backgroundColor: hex, borderWidth: 1, borderColor: t.fieldLine }} />
                </Pressable>
              );
            })}
          </View>
        </ScrollView>
      )}

      {isOpen && (
        <View style={{ gap: 14, maxWidth: 560 }}>
          <Choices many label="Seasons" options={lists.seasons.map(({ id, name }) => ({ id, label: name }))} chosen={filters.seasonIds} onChange={(seasonIds) => change({ seasonIds })} />
          {filters.seasonIds.length > 0 && (
            <Switch label="Only clothes marked with these seasons" hint="Otherwise, clothes without a season show too." isOn={filters.onlyMarkedSeasons} onChange={(onlyMarkedSeasons) => change({ onlyMarkedSeasons })} />
          )}
          <Switch label="Only favourites" isOn={filters.onlyFavourites} onChange={(onlyFavourites) => change({ onlyFavourites })} />
          {!forOutfit && (
            <View style={{ gap: 8 }}>
              <Text style={{ color: t.quiet, fontSize: 15 }}>Sort by</Text>
              <Choices label="Sort by" options={sorts.map((id) => ({ id, label: sortNames[id] }))} chosen={[filters.sort]} onChange={([sort]) => { if (sort) change({ sort }); }} />
            </View>
          )}
        </View>
      )}

      <View style={[styles.row, { minHeight: 44 }]}>
        <Text role="status" style={{ color: t.quiet, fontSize: 15 }}>{isFiltering(filters) ? `${found} of ${countItems(items.length)}` : countItems(items.length)}</Text>
        {isFiltering(filters) && (
          <Pressable role="button" onPress={() => onChange({ ...noFilters, sort: filters.sort })} style={{ padding: 10 }}>
            <Text style={{ color: t.accent, fontSize: 15 }}>Clear</Text>
          </Pressable>
        )}
        <View style={{ marginLeft: 'auto' }}>{children}</View>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: 10 },
  search: { flex: 1, flexDirection: 'row', alignItems: 'center', borderWidth: 1, paddingLeft: 12 },
  input: { flex: 1, minWidth: 0, paddingHorizontal: 10, paddingVertical: 11, fontSize: 16, outlineStyle: 'none' as 'solid', outlineWidth: 0 },
  more: { borderWidth: 1, paddingHorizontal: 16, paddingVertical: 12 },
  // Runs to the edge of a phone's screen, so it's clear that there is more.
  sideways: { marginHorizontal: -20, flexGrow: 0 },
  sidewaysContent: { paddingHorizontal: 20 },
  colour: { width: 40, height: 40, borderWidth: 3, padding: 2 },
});
