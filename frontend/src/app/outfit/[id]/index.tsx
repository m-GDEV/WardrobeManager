import { Link, useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { sortItems } from '@/outfits';
import type { AllLists, OutfitDetails } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { Button, Problem, useSubmit } from '@/ui/form';
import { ItemPicture } from '@/ui/itemPicture';
import { useIsWide } from '@/ui/layout';
import { Screen } from '@/ui/screen';
import { Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

const GAP = 12;

export default function Outfit() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const t = useTheme();
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  const { data: outfit, problem, load } = useLoad<OutfitDetails>(`/api/outfits/${id}`);
  const { data: lists } = useLoad<AllLists>('/api/lists');
  const columns = isWide ? 3 : 2;
  const size = Math.floor(((isWide ? 680 : width - 40) - GAP * (columns - 1)) / columns);
  const deleted = outfit?.items.filter((item) => item.deletedAt).length ?? 0;

  return (
    <Screen title={outfit ? (outfit.name ?? 'Outfit') : ' '} back="/outfits" bar={!!problem && !!outfit && <ProblemBar message={problem} retry={load} />}>
      {!outfit && !!problem && <Failed message={problem} retry={load} />}
      {outfit && lists && (
        <>
          <View style={styles.grid}>
            {sortItems(outfit.items, lists).map((item) => (
              <Link key={item.id} href={`/item/${item.id}`} asChild>
                <Pressable role="link"><ItemPicture item={item} width={size} /></Pressable>
              </Link>
            ))}
          </View>
          <View style={styles.actions}>
            {deleted > 0 && (
              <Text style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>
                {deleted === 1 ? 'One item is in Recently deleted. Restore it, or swap it for another one.' : `${deleted} items are in Recently deleted. Restore them, or swap them for others.`}
              </Text>
            )}
            <Button label={deleted > 0 ? 'Swap' : 'Edit'} onPress={() => router.push(`/outfit/${id}/edit`)} />
            <Delete id={id} />
          </View>
        </>
      )}
    </Screen>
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
      <Text role="alert" style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>{"This deletes the outfit. The clothes stay in your closet. It can't be undone."}</Text>
      <Button label="Delete this outfit" onPress={submit} disabled={busy} />
      <Button quiet label="Keep it" onPress={() => setIsAsking(false)} />
      <Problem>{problem}</Problem>
    </>
  );
}

const styles = StyleSheet.create({
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: GAP },
  actions: { gap: 12, maxWidth: 460, width: '100%' },
});
