import { Redirect, useLocalSearchParams, useRouter } from 'expo-router';
import { addDays, isDay, nameOfDay } from '@/days';
import { server } from '@/server/session';
import { useCloset } from '@/server/useCloset';
import { useToday } from '@/server/useToday';
import { OutfitForm } from '@/ui/outfitForm';
import { Screen } from '@/ui/screen';
import { Empty, Failed } from '@/ui/states';

/** Puts clothes together for one day, without saving them as an outfit. */
export default function BuildForDay() {
  const router = useRouter();
  const today = useToday();
  const { date } = useLocalSearchParams<{ date: string }>();
  const { closet, lists, problem, load } = useCloset();
  if (!isDay(date)) return <Redirect href="/week" />;

  return (
    <Screen title={nameOfDay(date, today)} back={`/day/${date}`}>
      {!!problem && <Failed message={problem} retry={load} />}
      {closet?.length === 0 && <Empty drawing="outfit" title="No clothes yet" text="Outfits start with clothes. Add a few first." action={{ label: 'Add clothes', href: '/add' }} />}
      {!!closet?.length && lists && (
        <OutfitForm
          closet={closet}
          lists={lists}
          saveLabel={date < today ? 'I wore this' : 'Wear this'}
          save={async (itemIds) => {
            await server.post('/api/plans', { date, itemIds, outfitId: null });
            router.dismissTo(date === today || date === addDays(today, 1) ? '/' : { pathname: '/week', params: { day: date } });
          }}
        />
      )}
    </Screen>
  );
}
