import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { RefreshControl, Text, View } from 'react-native';
import { cleanFilters, filterItems, groupItems, type Filters } from '@/filters';
import { countItems, groupNames } from '@/lists';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { failedOf, useLoad, useReloadWhile } from '@/server/useLoad';
import { FilterBar, keepFilters, readFilters } from '@/ui/filterBar';
import { ItemGrid, readView, ViewPicker } from '@/ui/itemGrid';
import { ItemPanel } from '@/ui/itemPanel';
import { useHasSide } from '@/ui/layout';
import { PageLink } from '@/ui/pageLink';
import { Screen } from '@/ui/screen';
import { Empty, Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';
import { useUploads } from '@/uploads';

export default function Closet() {
  const { added } = useUploads();
  const router = useRouter();
  const { item: asked } = useLocalSearchParams<{ item?: string }>();
  const hasSide = useHasSide();
  const picked = hasSide ? asked : undefined;
  const { data: items, problem, load } = useLoad<ItemSummary[]>('/api/items', added);

  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists } = allLists;
  const { failed, retry } = failedOf({ data: items, problem, load }, allLists);
  const t = useTheme();
  const [chosen, setChosen] = useState<Partial<Filters>>(() => readFilters('closet'));
  const filters = lists && { ...cleanFilters(chosen, lists), text: chosen.text ?? '' };
  const found = items && lists && filters && filterItems(items, lists, filters);
  const change = (next: Filters) => { setChosen(next); keepFilters('closet', next); };
  useReloadWhile(!!items?.some((item) => item.background === 'pending'), load);
  const toReview = items?.filter((item) => item.needsReview).length ?? 0;

  const [view, setView] = useState(readView);
  const choose = { lists, view, isBeside: hasSide, picked };

  return (
    <Screen
      title="Closet"
      bar={!!problem && !failed && <ProblemBar message={problem} retry={load} />}
      refreshControl={<RefreshControl refreshing={false} onRefresh={load} />}
      side={!!picked && <ItemPanel key={picked} id={picked} close={() => router.setParams({ item: undefined })} changed={() => void load()} />}>
      {!!failed && <Failed message={failed} retry={retry} />}
      {items?.length === 0 && <Empty drawing="hanger" title="Nothing here yet" text="Your clothes show up here once you add them." action={{ label: 'Add clothes', href: '/add' }} />}
      {toReview > 0 && <PageLink href="/review" label={`To review: ${countItems(toReview)}`} />}
      {!(items && lists) && !failed && <ItemGrid />}
      {!!items?.length && lists && filters && found && (
        <>
          <FilterBar items={items} lists={lists} found={found.length} filters={filters} onChange={change}><ViewPicker view={view} onChange={setView} /></FilterBar>
          {found.length === 0 && <Text style={{ color: t.text, fontSize: 16 }}>Nothing fits these filters.</Text>}
          {filters.sort !== 'type' ? <ItemGrid items={found} {...choose} /> : groupItems(found, lists).map((part) => (
            <View key={part.group ?? 'none'} style={{ gap: 12 }}>
              <Text role="heading" aria-level={2} style={{ color: t.text, fontSize: 19, fontWeight: '600' }}>{part.group ? groupNames[part.group] : 'No type yet'}</Text>
              <ItemGrid items={part.items} {...choose} />
            </View>
          ))}
        </>
      )}
    </Screen>
  );
}
