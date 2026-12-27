import { useRouter } from 'expo-router';
import { StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { addDays, nameOfDay, type Day } from '@/days';
import type { AllLists, ItemSummary, PlanDetails } from '@/server/api/types.gen';
import { isWeb, useSession } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { useToday } from '@/server/useToday';
import { Button, Note } from '@/ui/form';
import { useIsWide } from '@/ui/layout';
import { OutfitGrid } from '@/ui/outfitGrid';
import { PageLink } from '@/ui/pageLink';
import { Screen } from '@/ui/screen';
import { Empty, Failed, ProblemBar } from '@/ui/states';
import { headingFont, useTheme } from '@/ui/theme';

export default function Today() {
  const { state } = useSession();
  const isWide = useIsWide();
  const today = useToday();
  const tomorrow = addDays(today, 1);
  const { data: plans, problem, load } = useLoad<PlanDetails[]>(`/api/plans?from=${today}&to=${tomorrow}`);
  const { data: lists } = useLoad<AllLists>('/api/lists');
  const { data: closet } = useLoad<ItemSummary[]>('/api/items');
  const isEmpty = closet?.length === 0 && plans?.length === 0;

  return (
    <Screen title="Today" bar={!!problem && !!plans && <ProblemBar message={problem} retry={load} />}>
      {state.at === 'home' && state.isUpdateAvailable && (
        <Note>{isWeb ? 'A newer version is ready. Reload the page to get it.' : 'A newer version of the app is available.'}</Note>
      )}
      {!plans && !!problem && <Failed message={problem} retry={load} />}
      {isEmpty && <Empty drawing="washingLine" title="Nothing planned" text="Outfits start with clothes. Add a few first." action={{ label: 'Add clothes', href: '/add' }} />}
      {plans && lists && closet && !isEmpty && (
        <>
          <View style={isWide ? styles.sideBySide : { gap: 36 }}>
            <DayPlan day={today} plans={plans.filter(({ date }) => date === today)} lists={lists} />
            <View style={{ gap: 16, flex: isWide ? 1 : undefined }}>
              <TomorrowTitle day={tomorrow} today={today} />
              <DayPlan day={tomorrow} plans={plans.filter(({ date }) => date === tomorrow)} lists={lists} isQuiet />
            </View>
          </View>
          <View style={{ maxWidth: 460, paddingTop: 12 }}><PageLink href="/week" label="Week plan" /></View>
        </>
      )}
    </Screen>
  );
}

function TomorrowTitle({ day, today }: { day: Day; today: Day }) {
  const t = useTheme();
  return <Text role="heading" aria-level={2} style={{ fontFamily: headingFont, fontSize: 28, color: t.text }}>{nameOfDay(day, today)}</Text>;
}

function DayPlan({ day, plans, lists, isQuiet = false }: { day: Day; plans: PlanDetails[]; lists: AllLists; isQuiet?: boolean }) {
  const t = useTheme();
  const router = useRouter();
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  // One outfit gets the room. Several go next to each other.
  const room = Math.min(isWide ? 340 : width - 40, 420);
  const size = plans.length > 1 ? Math.floor((room - 12) / 2) : isQuiet ? Math.floor(room * 0.6) : room;
  return (
    <View style={{ gap: 14, width: room }}>
      {plans.length === 0 && <Text style={{ color: t.quiet, fontSize: 16 }}>Nothing planned yet.</Text>}
      <OutfitGrid outfits={plans.map((plan) => ({ ...plan, note: plan.isSkipped ? 'Skipped' : undefined }))} lists={lists} size={size} onPress={(id) => router.push(`/planned/${id}`)} />
      <Button quiet={isQuiet || plans.length > 0} label={plans.length > 0 ? 'Add another outfit' : 'Plan an outfit'} onPress={() => router.push(`/day/${day}`)} />
    </View>
  );
}

const styles = StyleSheet.create({ sideBySide: { flexDirection: 'row', gap: 60 } });
