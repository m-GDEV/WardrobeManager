import { getCalendars } from 'expo-localization';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { addDays, isDay, nameOfDay, shortDate, weekOf } from '@/days';
import type { AllLists, PlanDetails } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { useToday } from '@/server/useToday';
import { Icon } from '@/ui/drawings';
import { OutfitGrid } from '@/ui/outfitGrid';
import { Screen } from '@/ui/screen';
import { Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** The device counts from 1 for Sunday. Some browsers don't say, and then it's Monday. */
const firstWeekday = () => (getCalendars()[0]?.firstWeekday ?? 2) - 1;

export default function Week() {
  const t = useTheme();
  const router = useRouter();
  const today = useToday();
  const { day } = useLocalSearchParams<{ day?: string }>();
  const days = weekOf(day && isDay(day) ? day : today, firstWeekday());
  const { data, problem, load } = useLoad<PlanDetails[]>(`/api/plans?from=${days[0]}&to=${days[6]}`);
  const { data: lists } = useLoad<AllLists>('/api/lists');
  // While another week loads, the old one is still here.
  const plans = data?.filter(({ date }) => days.includes(date));
  const move = (count: number) => router.setParams({ day: addDays(days[0]!, count) });

  return (
    <Screen title="Week plan" back="/" bar={!!problem && !!plans && <ProblemBar message={problem} retry={load} />}>
      <View style={styles.weeks}>
        <Pressable role="button" aria-label="Previous week" onPress={() => move(-7)} style={styles.arrow}><Icon name="back" colour={t.accent} /></Pressable>
        <Text role="status" style={{ color: t.text, fontSize: 16 }}>{shortDate(days[0]!)} to {shortDate(days[6]!)}</Text>
        <Pressable role="button" aria-label="Next week" onPress={() => move(7)} style={styles.arrow}><Icon name="open" colour={t.accent} /></Pressable>
      </View>
      {!plans && !!problem && <Failed message={problem} retry={load} />}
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
    </Screen>
  );
}

const styles = StyleSheet.create({
  weeks: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', maxWidth: 360 },
  arrow: { padding: 12, marginHorizontal: -12 },
  day: { borderBottomWidth: 1, paddingTop: 16, paddingBottom: 6, gap: 10 },
  add: { alignSelf: 'flex-start', paddingVertical: 10, paddingRight: 12 },
});
