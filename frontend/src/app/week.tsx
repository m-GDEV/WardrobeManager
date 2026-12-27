import { getCalendars } from 'expo-localization';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { addDays, isDay, nameOfDay, shortDate, weekOf, type Day } from '@/days';
import type { AllLists, ItemSummary, PlanDetails } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useCloset } from '@/server/useCloset';
import { failedOf, useLoad } from '@/server/useLoad';
import { useToday } from '@/server/useToday';
import { Icon } from '@/ui/drawings';
import { Button, Problem, useSubmit } from '@/ui/form';
import { OutfitGrid } from '@/ui/outfitGrid';
import { Screen } from '@/ui/screen';
import { Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';
import { useShuffle } from '@/ui/useShuffle';

/** The device counts from 1 for Sunday. Some browsers don't say, and then it's Monday. */
const firstWeekday = () => (getCalendars()[0]?.firstWeekday ?? 2) - 1;

export default function Week() {
  const t = useTheme();
  const router = useRouter();
  const today = useToday();
  const { day } = useLocalSearchParams<{ day?: string }>();
  const days = weekOf(day && isDay(day) ? day : today, firstWeekday());
  const { data, problem, load } = useLoad<PlanDetails[]>(`/api/plans?from=${days[0]}&to=${days[6]}`);
  const all = useCloset();
  const { closet, lists } = all;
  const { failed, retry } = failedOf({ data, problem, load }, { data: closet && lists, problem: all.problem, load: all.load });
  // While another week loads, the old one is still here.
  const plans = data?.filter(({ date }) => days.includes(date));
  const move = (count: number) => router.setParams({ day: addDays(days[0]!, count) });

  return (
    <Screen title="Week plan" back="/" bar={!!problem && !failed && <ProblemBar message={problem} retry={load} />}>
      <View style={styles.weeks}>
        <Pressable role="button" aria-label="Previous week" onPress={() => move(-7)} style={styles.arrow}><Icon name="back" colour={t.accent} /></Pressable>
        <Text role="status" style={{ color: t.text, fontSize: 16 }}>{shortDate(days[0]!)} to {shortDate(days[6]!)}</Text>
        <Pressable role="button" aria-label="Next week" onPress={() => move(7)} style={styles.arrow}><Icon name="open" colour={t.accent} /></Pressable>
      </View>
      {!!failed && <Failed message={failed} retry={retry} />}
      {plans && lists && (
        <View>
          {days.map((date) => {
            const name = nameOfDay(date, today);
            const own = plans.filter((plan) => plan.date === date);
            return (
              <View key={date} role="group" aria-label={name} style={[styles.day, { borderColor: t.line }]}>
                <Text style={{ color: date < today ? t.quiet : t.text, fontSize: 16, fontWeight: date === today ? '600' : '400' }}>{name}</Text>
                {own.length > 0 && (
                  <OutfitGrid outfits={own.map((plan) => ({ ...plan, note: plan.isSkipped ? 'Skipped' : undefined }))} lists={lists} size={96} onPress={(id) => router.push(`/planned/${id}`)} />
                )}
                <Pressable role="button" aria-label={own.length > 0 ? `Add another outfit: ${name}` : `Plan an outfit: ${name}`} onPress={() => router.push(`/day/${date}`)} style={styles.add}>
                  <Text style={{ color: t.accent, fontSize: 15 }}>{own.length > 0 ? 'Add another' : date < today ? 'Add what you wore' : 'Plan an outfit'}</Text>
                </Pressable>
              </View>
            );
          })}
        </View>
      )}
      {plans && lists && closet && <FillDays days={days.filter((date) => date >= today && !plans.some((plan) => plan.date === date))} plans={plans} closet={closet} lists={lists} changed={load} />}
    </Screen>
  );
}

/** Shuffles an outfit for each empty day. It avoids what is already planned that week as long as there is something else. */
function FillDays({ days, plans, closet, lists, changed }: { days: Day[]; plans: PlanDetails[]; closet: ItemSummary[]; lists: AllLists; changed: () => Promise<void> }) {
  const t = useTheme();
  const { canShuffle, filterText, shuffle } = useShuffle(closet, lists);
  const { busy, problem, submit } = useSubmit(async () => {
    const used = plans.flatMap(({ items }) => items.map(({ id }) => id));
    try {
      for (const date of days) {
        const itemIds = shuffle(used).rows.map(({ itemId }) => itemId);
        await server.post('/api/plans', { date, itemIds, outfitId: null });
        used.push(...itemIds);
      }
    } finally {
      // When one fails, the days before it are still planned.
      await changed();
    }
  });
  if (!canShuffle || (days.length === 0 && !busy)) return null;
  return (
    <View style={{ gap: 10, maxWidth: 460, width: '100%' }}>
      <Button label={days.length === 1 ? 'Fill the empty day' : 'Fill the empty days'} onPress={submit} disabled={busy} />
      {!!filterText && <Text style={{ color: t.quiet, fontSize: 14 }}>With your filters: {filterText}</Text>}
      <Problem>{problem}</Problem>
    </View>
  );
}

const styles = StyleSheet.create({
  weeks: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', maxWidth: 360 },
  arrow: { padding: 12, marginHorizontal: -12 },
  day: { borderBottomWidth: 1, paddingTop: 16, paddingBottom: 6, gap: 10 },
  add: { alignSelf: 'flex-start', paddingVertical: 10, paddingRight: 12 },
});
