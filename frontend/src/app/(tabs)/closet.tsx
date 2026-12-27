import { RefreshControl } from 'react-native';
import { countItems } from '@/lists';
import type { ItemSummary } from '@/server/api/types.gen';
import { useLoad, useReloadWhile } from '@/server/useLoad';
import { ItemGrid } from '@/ui/itemGrid';
import { PageLink } from '@/ui/pageLink';
import { Screen } from '@/ui/screen';
import { Empty, Failed, ProblemBar } from '@/ui/states';
import { useUploads } from '@/uploads';

export default function Closet() {
  const { added } = useUploads();
  const { data: items, problem, load } = useLoad<ItemSummary[]>('/api/items', added);

  useReloadWhile(!!items?.some((item) => item.background === 'pending'), load);
  const toReview = items?.filter((item) => item.needsReview).length ?? 0;

  return (
    <Screen title="Closet" bar={!!problem && !!items && <ProblemBar message={problem} retry={load} />} refreshControl={<RefreshControl refreshing={false} onRefresh={load} />}>
      {!items && !!problem && <Failed message={problem} retry={load} />}
      {items?.length === 0 && <Empty drawing="hanger" title="Nothing here yet" text="Your clothes show up here once you add them." action={{ label: 'Add clothes', href: '/add' }} />}
      {toReview > 0 && <PageLink href="/review" label={`To review: ${countItems(toReview)}`} />}
      {(items ? items.length > 0 : !problem) && <ItemGrid items={items} />}
    </Screen>
  );
}
