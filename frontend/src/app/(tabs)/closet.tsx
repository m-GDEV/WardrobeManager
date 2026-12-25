import { Screen } from '@/ui/screen';
import { Empty } from '@/ui/states';

export default function Closet() {
  return (
    <Screen title="Closet">
      <Empty drawing="hanger" title="Nothing here yet" text="Your clothes show up here once you add them." action={{ label: 'Add clothes', href: '/add' }} />
    </Screen>
  );
}
