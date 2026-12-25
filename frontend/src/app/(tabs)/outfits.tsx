import { Screen } from '@/ui/screen';
import { Empty } from '@/ui/states';

export default function Outfits() {
  return (
    <Screen title="Outfits">
      <Empty drawing="outfit" title="No outfits yet" text="Add a few clothes first, then put them together here." action={{ label: 'Add clothes', href: '/add' }} />
    </Screen>
  );
}
