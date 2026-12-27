import { Text } from 'react-native';
import type { ItemSummary } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { ItemGrid } from '@/ui/itemGrid';
import { Screen } from '@/ui/screen';
import { Empty, Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

export default function Deleted() {
  const t = useTheme();
  const { data: items, problem, load } = useLoad<ItemSummary[]>('/api/items/deleted');

  return (
    <Screen title="Recently deleted" back="/settings" bar={!!problem && !!items && <ProblemBar message={problem} retry={load} />}>
      {!items && !!problem && <Failed message={problem} retry={load} />}
      {items?.length === 0 && <Empty drawing="hanger" title="Nothing deleted" text="Deleted clothes wait here, in case you want them back." />}
      {!!items?.length && <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24 }}>These stay here until you restore them or delete them forever.</Text>}
      {(items ? items.length > 0 : !problem) && <ItemGrid isInner items={items} />}
    </Screen>
  );
}
