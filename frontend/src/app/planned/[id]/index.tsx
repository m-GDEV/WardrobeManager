import { useLocalSearchParams, useRouter } from 'expo-router';
import { Text, View } from 'react-native';
import { nameOfDay } from '@/days';
import type { AllLists, PlanDetails, SavedOutfit } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { failedOf, useLoad } from '@/server/useLoad';
import { useToday } from '@/server/useToday';
import { Button, Problem, useSubmit } from '@/ui/form';
import { deletedNote, ItemPictures } from '@/ui/itemPictures';
import { Screen } from '@/ui/screen';
import { Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** What the user planned or wore on one day. Changing it here doesn't change the saved outfit. */
export default function Planned() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const today = useToday();
  const { data: plan, problem, load } = useLoad<PlanDetails>(`/api/plans/${id}`);
  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists } = allLists;
  const { failed, retry } = failedOf({ data: plan, problem, load }, allLists);

  return (
    <Screen title={plan ? nameOfDay(plan.date, today) : ' '} back="/week" bar={!!problem && !failed && <ProblemBar message={problem} retry={load} />}>
      {!!failed && <Failed message={failed} retry={retry} />}
      {plan && lists && (
        <>
          <ItemPictures items={plan.items} lists={lists} />
          <Actions plan={plan} isPast={plan.date < today} changed={load} />
        </>
      )}
    </Screen>
  );
}

function Actions({ plan, isPast, changed }: { plan: PlanDetails; isPast: boolean; changed: () => Promise<void> }) {
  const t = useTheme();
  const router = useRouter();
  const skip = useSubmit(async () => { await server.put(`/api/plans/${plan.id}/skipped`, { isSkipped: !plan.isSkipped }); await changed(); });
  const keep = useSubmit(async () => {
    const saved: SavedOutfit = await (await server.post('/api/outfits', { name: null, itemIds: plan.items.map((item) => item.id) })).json();
    router.push(`/outfit/${saved.id}`);
  });
  const remove = useSubmit(async () => {
    await server.remove(`/api/plans/${plan.id}`);
    if (router.canGoBack()) router.back();
    else router.replace('/week');
  });
  const note = deletedNote(plan.items);
  return (
    <View style={{ gap: 12, maxWidth: 460, width: '100%' }}>
      {!!note && <Text style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>{note}</Text>}
      {(plan.isSkipped || isPast) && (
        <Text role="status" style={{ color: t.quiet, fontSize: 16, lineHeight: 24 }}>
          {plan.isSkipped ? "Skipped. This doesn't count as worn." : 'This counts as worn.'}
        </Text>
      )}
      <Button label={note ? 'Swap' : 'Change'} onPress={() => router.push(`/planned/${plan.id}/edit`)} />
      <Button quiet label={plan.isSkipped ? (isPast ? 'I did wear this' : "Don't skip it") : (isPast ? "I didn't wear this" : 'Skip it')} onPress={skip.submit} disabled={skip.busy} />
      {!plan.copiedFromOutfitId && !note && <Button quiet label="Save as an outfit" onPress={keep.submit} disabled={keep.busy} />}
      <Button quiet label="Remove from this day" onPress={remove.submit} disabled={remove.busy} />
      <Problem>{skip.problem || keep.problem || remove.problem}</Problem>
    </View>
  );
}
