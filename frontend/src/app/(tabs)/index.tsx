import { isWeb, useSession } from '@/server/session';
import { Note } from '@/ui/form';
import { Screen } from '@/ui/screen';
import { Empty } from '@/ui/states';

export default function Today() {
  const { state } = useSession();
  return (
    <Screen title="Today">
      {state.at === 'home' && state.isUpdateAvailable && (
        <Note>{isWeb ? 'A newer version is ready. Reload the page to get it.' : 'A newer version of the app is available.'}</Note>
      )}
      <Empty drawing="washingLine" title="Nothing planned" text="Outfits start with clothes. Add a few first." action={{ label: 'Add clothes', href: '/add' }} />
    </Screen>
  );
}
