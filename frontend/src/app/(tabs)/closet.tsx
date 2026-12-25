import { RefreshControl, View, useWindowDimensions } from 'react-native';
import type { ItemSummary } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { useIsWide } from '@/ui/layout';
import { Photo } from '@/ui/photo';
import { Screen } from '@/ui/screen';
import { Empty, Failed, PhotoPlaceholders, ProblemBar } from '@/ui/states';
import { useUploads } from '@/uploads';

const GAP = 12;

export default function Closet() {
  const { added } = useUploads();
  const { data: items, problem, load } = useLoad<ItemSummary[]>('/api/items', added);
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  const room = isWide ? Math.min(width - 230, 1200) - 80 : width - 40;
  const columns = Math.max(2, Math.floor(room / 220));
  const size = Math.floor((room - GAP * (columns - 1)) / columns);

  return (
    <Screen title="Closet" bar={!!problem && !!items && <ProblemBar message={problem} retry={load} />} refreshControl={<RefreshControl refreshing={false} onRefresh={load} />}>
      {!items && !problem && <PhotoPlaceholders columns={columns} size={size} gap={GAP} />}
      {!items && !!problem && <Failed message={problem} retry={load} />}
      {items?.length === 0 && <Empty drawing="hanger" title="Nothing here yet" text="Your clothes show up here once you add them." action={{ label: 'Add clothes', href: '/add' }} />}
      {!!items?.length && (
        <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: GAP }}>
          {items.map((item) => <Photo key={item.id} id={item.photoId} size="small" width={size} label="A piece of clothing" />)}
        </View>
      )}
    </Screen>
  );
}
