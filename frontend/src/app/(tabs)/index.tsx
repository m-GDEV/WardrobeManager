import { Link, useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { addDays, nameOfDay, type Day } from '@/days';
import { sortItems } from '@/outfits';
import type { AllLists, ItemSummary, PlanDetails, PlannedOutfitId } from '@/server/api/types.gen';
import { isWeb, server, useSession } from '@/server/session';
import { failedOf, useLoad } from '@/server/useLoad';
import { useToday } from '@/server/useToday';
import { Icon } from '@/ui/drawings';
import { Button, Note, Problem, useSubmit } from '@/ui/form';
import { useHasSide, useIsWide } from '@/ui/layout';
import { OutfitGrid } from '@/ui/outfitGrid';
import { PageLink } from '@/ui/pageLink';
import { Screen } from '@/ui/screen';
import { Empty, Failed, PhotoPlaceholders, ProblemBar } from '@/ui/states';
import { headingFont, useTheme } from '@/ui/theme';
import { UpdateNote } from '@/ui/updateNote';
import { missText, useShuffle } from '@/ui/useShuffle';

export default function Today() {
  const t = useTheme();
  const { state } = useSession();
  const isWide = useIsWide();
  const hasSide = useHasSide();
  const today = useToday();
  const tomorrow = addDays(today, 1);
  const later = [2, 3, 4, 5, 6].map((count) => addDays(today, count));
  const { data, problem, load } = useLoad<PlanDetails[]>(`/api/plans?from=${today}&to=${later.at(-1)}`);
  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists } = allLists;
  // After midnight, the days that were loaded are the old ones for a moment.
  const plans = data?.filter(({ date }) => date >= today);
  const allItems = useLoad<ItemSummary[]>('/api/items');
  const { data: closet } = allItems;
  const { failed, retry } = failedOf({ data: data, problem, load }, allLists, allItems);
  const { width } = useWindowDimensions();
  const isEmpty = closet?.length === 0 && plans?.length === 0;

  return (
    <Screen title="Today" bar={!!problem && !failed && <ProblemBar message={problem} retry={load} />}>
      {state.at === 'home' && state.isUpdateAvailable && (
        <Note>{isWeb ? 'A newer version is ready. Reload the page to get it.' : 'A newer version of the app is available.'}</Note>
      )}
      <UpdateNote />
      {!!failed && <Failed message={failed} retry={retry} />}
      {!(plans && lists && closet) && !failed && <PhotoPlaceholders columns={2} size={(Math.min(width - 40, 420) - 12) / 2} gap={12} />}
      {isEmpty && <Empty drawing="washingLine" title="Nothing planned" text="Outfits start with clothes. Add a few first." action={{ label: 'Add clothes', href: '/add' }} />}
      {plans && lists && closet && !isEmpty && (
        <>
          <View style={hasSide ? [styles.sideBySide, { borderColor: t.line }] : { gap: 36 }}>
            <DayPlan day={today} plans={plans.filter(({ date }) => date === today)} others={plans.filter(({ date }) => date === tomorrow)} lists={lists} closet={closet} changed={load} />
            <View style={hasSide ? [styles.tomorrow, { borderColor: t.line }] : { gap: 16 }}>
              <Title>{nameOfDay(tomorrow, today)}</Title>
              <DayPlan day={tomorrow} plans={plans.filter(({ date }) => date === tomorrow)} others={plans.filter(({ date }) => date === today)} lists={lists} closet={closet} changed={load} isQuiet />
            </View>
          </View>
          {isWide
            ? <ComingDays days={later} today={today} plans={plans} lists={lists} />
            : <View style={{ paddingTop: 12 }}><PageLink href="/week" label="Week plan" /></View>}
        </>
      )}
    </Screen>
  );
}

/** The days after tomorrow in a row, on a computer. */
function ComingDays({ days, today, plans, lists }: { days: Day[]; today: Day; plans: PlanDetails[]; lists: AllLists }) {
  const t = useTheme();
  const router = useRouter();
  return (
    <View style={{ gap: 18 }}>
      <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
        <Title>Coming days</Title>
        <Link href="/week" style={{ color: t.accent, fontSize: 16, padding: 10 }}>Week plan</Link>
      </View>
      <View style={{ flexDirection: 'row', gap: 14 }}>
        {days.map((day) => {
          const name = nameOfDay(day, today);
          const own = plans.filter(({ date }) => date === day);
          return (
            <View key={day} role="group" aria-label={name} style={[styles.day, { borderColor: t.line }]}>
              <Text numberOfLines={1} style={{ color: t.text, fontSize: 15 }}>{name.split(' ')[0]}</Text>
              {own.length > 0
                ? <OutfitGrid outfits={own.map((plan) => ({ ...plan, note: plan.isSkipped ? 'Skipped' : undefined }))} lists={lists} size={88} onPress={(id) => router.push(`/planned/${id}`)} />
                : (
                  <Pressable role="button" aria-label={`Plan an outfit: ${name}`} onPress={() => router.push(`/day/${day}`)} style={[styles.empty, { borderColor: t.fieldLine }]}>
                    <Icon name="add" colour={t.accent} />
                  </Pressable>
                )}
            </View>
          );
        })}
      </View>
    </View>
  );
}

function Title({ children }: { children: string }) {
  const t = useTheme();
  return <Text role="heading" aria-level={2} style={{ fontFamily: headingFont, fontSize: 28, color: t.text }}>{children}</Text>;
}

type DayProps = { day: Day; plans: PlanDetails[]; /** What's planned on the other day. Shuffle avoids those clothes. */ others: PlanDetails[]; lists: AllLists; closet: ItemSummary[]; changed: () => Promise<void>; isQuiet?: boolean };

function DayPlan({ day, plans, others, lists, closet, changed, isQuiet = false }: DayProps) {
  const t = useTheme();
  const router = useRouter();
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  const hasSide = useHasSide();
  const { canShuffle, filterText, shuffle } = useShuffle(closet, lists);
  const [note, setNote] = useState('');
  // Only an outfit from Shuffle gets replaced by the next one. What the user chose stays.
  const [shuffled, setShuffled] = useState('');
  const now = plans.find(({ id }) => id === shuffled);
  const pick = useSubmit(async () => {
    const next = shuffle([...others, ...(now ? [now] : [])].flatMap(({ items }) => items.map(({ id }) => id)));
    const itemIds = next.rows.map(({ itemId }) => itemId);
    if (now) await server.put(`/api/plans/${now.id}/items`, { itemIds });
    else setShuffled(((await (await server.post('/api/plans', { date: day, itemIds, outfitId: null })).json()) as PlannedOutfitId).id);
    setNote(missText(next));
    await changed();
  });
  // One outfit gets the room. Several go next to each other.
  const room = isWide ? (isQuiet ? 220 : hasSide ? 340 : 300) : Math.min(width - 40, 420);
  const size = plans.length > 1 ? Math.floor((room - 12) / 2) : isQuiet && !isWide ? Math.floor(room * 0.6) : room;
  // On a computer, what can be done sits next to the big outfit of today.
  const isBeside = isWide && !isQuiet;
  const pieces = isBeside && plans.length === 1 ? sortItems(plans[0]!.items, lists) : [];
  return (
    <View style={isBeside ? styles.big : { gap: 14, width: room }}>
      <View style={{ width: room }}>
        {plans.length === 0 && (isWide
          ? <View style={[styles.nothing, { height: isQuiet ? 180 : 340, borderColor: t.fieldLine }]}><Text style={{ color: t.quiet, fontSize: 16 }}>Nothing planned yet.</Text></View>
          : <Text style={{ color: t.quiet, fontSize: 16 }}>Nothing planned yet.</Text>)}
        <OutfitGrid outfits={plans.map((plan) => ({ ...plan, note: plan.isSkipped ? 'Skipped' : undefined }))} lists={lists} size={size} dealt={shuffled} onPress={(id) => router.push(`/planned/${id}`)} />
      </View>
      <View style={[{ gap: 14 }, isBeside && { flex: 1, maxWidth: 320 }]}>
        {pieces.length > 0 && (
          <View>
            {pieces.map((item) => (
              <Text key={item.id} numberOfLines={1} style={[styles.piece, { color: t.text, borderColor: t.line }]}>{item.name ?? lists.categories.find(({ id }) => id === item.categoryId)?.name ?? 'No type yet'}</Text>
            ))}
          </View>
        )}
        {canShuffle && (plans.length === 0 || now) && (
          <>
            <Button quiet={isQuiet} label={now ? 'Shuffle again' : 'Shuffle'} onPress={pick.submit} disabled={pick.busy} />
            {!!filterText && <Text style={{ color: t.quiet, fontSize: 14 }}>With your filters: {filterText}</Text>}
            {!!note && <Text role="status" style={{ color: t.text, fontSize: 15, lineHeight: 22 }}>{note}</Text>}
            <Problem>{pick.problem}</Problem>
          </>
        )}
        <Button quiet={isQuiet || canShuffle || plans.length > 0} label={plans.length > 0 ? 'Add another outfit' : 'Plan an outfit'} onPress={() => router.push(`/day/${day}`)} />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  sideBySide: { flexDirection: 'row', gap: 40, borderBottomWidth: 1, paddingBottom: 36 },
  tomorrow: { gap: 16, borderLeftWidth: 1, paddingLeft: 40 },
  big: { flex: 1, flexDirection: 'row', gap: 32 },
  piece: { fontSize: 16, borderBottomWidth: 1, paddingVertical: 10 },
  nothing: { borderWidth: 1, borderStyle: 'dashed', alignItems: 'center', justifyContent: 'center' },
  day: { flex: 1, borderTopWidth: 1, paddingTop: 12, gap: 12 },
  empty: { width: 88, height: 88, borderWidth: 1, borderStyle: 'dashed', alignItems: 'center', justifyContent: 'center' },
});
