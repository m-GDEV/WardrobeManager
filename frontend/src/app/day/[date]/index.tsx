import { Redirect, useLocalSearchParams, useRouter } from 'expo-router';
import { Text, View } from 'react-native';
import { isDay, nameOfDay } from '@/days';
import type { AllLists, OutfitDetails } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { failedOf, useLoad } from '@/server/useLoad';
import { useToday } from '@/server/useToday';
import { Button, Problem, useSubmit } from '@/ui/form';
import { useColumns } from '@/ui/itemGrid';
import { OutfitGrid } from '@/ui/outfitGrid';
import { Screen } from '@/ui/screen';
import { Failed } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** Choose what to wear on a day: something new, or a saved outfit. */
export default function PlanDay() {
  const t = useTheme();
  const router = useRouter();
  const today = useToday();
  const { size } = useColumns(true);
  const { date } = useLocalSearchParams<{ date: string }>();
  const { data: outfits, problem, load } = useLoad<OutfitDetails[]>('/api/outfits');
  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists } = allLists;
  const { failed, retry } = failedOf({ data: outfits, problem, load }, allLists);
  const plan = useSubmit(async (outfitId: string) => {
    await server.post('/api/plans', { date, outfitId, itemIds: null });
    if (router.canGoBack()) router.back();
    else router.replace('/week');
  });
  if (!isDay(date)) return <Redirect href="/week" />;

  return (
    <Screen title={nameOfDay(date, today)} back="/week">
      <View style={{ maxWidth: 460, width: '100%', gap: 12 }}>
        <Button label="Build something new" onPress={() => router.push(`/day/${date}/build`)} />
        <Problem>{plan.problem}</Problem>
      </View>
      {!!failed && <Failed message={failed} retry={retry} />}
      {!!outfits?.length && lists && (
        <>
          <Text role="heading" aria-level={2} style={{ color: t.text, fontSize: 19, fontWeight: '600' }}>Or choose an outfit</Text>
          <OutfitGrid role="button" outfits={outfits} lists={lists} size={size} disabled={plan.busy} onPress={plan.submit} />
        </>
      )}
    </Screen>
  );
}
