import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { addDays, nameOfDay } from '@/days';
import type { AllLists, OutfitDetails } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { failedOf, useLoad } from '@/server/useLoad';
import { useToday } from '@/server/useToday';
import { Choices } from '@/ui/choices';
import { Button, Problem, useSubmit } from '@/ui/form';
import { deletedNote, ItemPictures } from '@/ui/itemPictures';
import { Screen } from '@/ui/screen';
import { Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

export default function Outfit() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const t = useTheme();
  const { data: outfit, problem, load } = useLoad<OutfitDetails>(`/api/outfits/${id}`);
  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists } = allLists;
  const { failed, retry } = failedOf({ data: outfit, problem, load }, allLists);
  const note = outfit ? deletedNote(outfit.items) : '';

  return (
    <Screen title={outfit ? (outfit.name ?? 'Outfit') : ' '} back="/outfits" bar={!!problem && !failed && <ProblemBar message={problem} retry={load} />}>
      {!!failed && <Failed message={failed} retry={retry} />}
      {outfit && lists && (
        <>
          <ItemPictures items={outfit.items} lists={lists} />
          <View style={styles.actions}>
            {note ? (
              <>
                <Text style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>{note}</Text>
                <Button label="Swap" onPress={() => router.push(`/outfit/${id}/edit`)} />
              </>
            ) : (
              <>
                <Plan outfitId={id} />
                <Button quiet label="Edit" onPress={() => router.push(`/outfit/${id}/edit`)} />
              </>
            )}
            <Delete id={id} />
          </View>
        </>
      )}
    </Screen>
  );
}

/** Puts the outfit on one of the next seven days. */
function Plan({ outfitId }: { outfitId: string }) {
  const t = useTheme();
  const today = useToday();
  const router = useRouter();
  const [isOpen, setIsOpen] = useState(false);
  const [day, setDay] = useState('');
  const { busy, problem, submit } = useSubmit(async () => {
    await server.post('/api/plans', { date: day, outfitId, itemIds: null });
    router.push('/week');
    setIsOpen(false);
  });
  if (!isOpen) return <Button label="Plan this outfit" onPress={() => { setDay(today); setIsOpen(true); }} />;
  const days = Array.from({ length: 7 }, (_, i) => addDays(today, i));
  return (
    <>
      <Text style={{ color: t.text, fontSize: 16 }}>When do you want to wear it?</Text>
      <Choices label="Day" options={days.map((id) => ({ id, label: nameOfDay(id, today) }))} chosen={[day]} onChange={([next]) => { if (next) setDay(next); }} />
      <Problem>{problem}</Problem>
      <Button label={`Wear it ${day === today || day === addDays(today, 1) ? nameOfDay(day, today).toLowerCase() : `on ${nameOfDay(day, today)}`}`} onPress={submit} disabled={busy} />
      <Button quiet label="Cancel" onPress={() => setIsOpen(false)} />
    </>
  );
}

function Delete({ id }: { id: string }) {
  const t = useTheme();
  const router = useRouter();
  const [isAsking, setIsAsking] = useState(false);
  const { busy, problem, submit } = useSubmit(async () => { await server.remove(`/api/outfits/${id}`); router.dismissTo('/outfits'); });
  if (!isAsking) return <Button quiet label="Delete" onPress={() => setIsAsking(true)} />;
  return (
    <>
      <Text role="alert" style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>{"This deletes the outfit. The clothes stay in your closet, and the days you planned it on stay too. It can't be undone."}</Text>
      <Button label="Delete this outfit" onPress={submit} disabled={busy} />
      <Button quiet label="Keep it" onPress={() => setIsAsking(false)} />
      <Problem>{problem}</Problem>
    </>
  );
}

const styles = StyleSheet.create({ actions: { gap: 12, maxWidth: 460, width: '100%' } });
