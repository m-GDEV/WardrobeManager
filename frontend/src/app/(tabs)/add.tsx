import { Link, useFocusEffect, useRouter } from 'expo-router';
import { useCallback, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { countItems } from '@/lists';
import type { ItemSummary } from '@/server/api/types.gen';
import { server, isWeb, useSession } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { Switch } from '@/ui/choices';
import { Button, Problem, useSubmit } from '@/ui/form';
import { PageLink } from '@/ui/pageLink';
import { Screen } from '@/ui/screen';
import { ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';
import { uploads, useUploads } from '@/uploads';
import { choosePhotos, onDrop, place, takePhoto } from '@/uploads/device';
import type { Upload } from '@/uploads/queue';
import { sendTryOut } from '@/uploads/tryOut';

export default function Add() {
  const t = useTheme();
  const { uploads: all, sending, added, pause } = useUploads();
  const mine = all.filter((upload) => upload.server === server.address());
  const { state } = useSession();
  const [changed, setChanged] = useState<boolean>();
  const removeBackground = changed ?? (state.at === 'home' && state.me.removeBackgroundsByDefault);
  const add = useCallback((photos: Upload[]) => uploads.add(photos.map((photo) => ({ ...photo, removeBackground }))), [removeBackground]);
  const choose = useSubmit(async () => add(await choosePhotos()));
  const take = useSubmit(async () => { if (takePhoto) add(await takePhoto()); });
  useFocusEffect(useCallback(() => onDrop(add), [add]));

  return (
    <Screen title="Add" bar={!!pause && mine.length > 0 && <ProblemBar message={pause} retry={() => void uploads.run()} />}>
      <View style={styles.column}>
        {takePhoto && <Button label="Take a photo" onPress={take.submit} disabled={take.busy} />}
        <Button quiet={!!takePhoto} label="Choose photos" onPress={choose.submit} disabled={choose.busy} />
        {isWeb && <Text style={{ color: t.quiet, fontSize: 15 }}>You can also drop photos anywhere on this page.</Text>}
        <Switch label="Remove the background" hint="It takes a moment longer. The original always stays." isOn={removeBackground} onChange={setChanged} />
        <Problem>{take.problem || choose.problem}</Problem>
        <Shop removeBackground={removeBackground} />
        {added > 0 && (
          <Text role="status" style={{ color: t.text, fontSize: 16 }}>
            {added === 1 ? '1 photo added. ' : `${added} photos added. `}
            <Link href="/review" style={{ color: t.accent, textDecorationLine: 'underline' }}>Fill in the details</Link>
          </Text>
        )}
        {mine.map((upload) => (
          <View key={upload.id} style={[styles.row, { borderColor: t.line }]}>
            <View style={{ flex: 1, gap: 4 }}>
              <Text numberOfLines={1} style={{ color: t.text, fontSize: 16 }}>{upload.name}</Text>
              {upload.problem ? <Problem>{upload.problem}</Problem>
                : <Text style={{ color: t.quiet, fontSize: 14 }}>{upload.id === sending ? 'Uploading' : 'Waiting'}</Text>}
            </View>
            {upload.isDuplicate && (
              <Pressable role="button" aria-label={`Add ${upload.name} anyway`} onPress={() => uploads.addAnyway(upload)} style={styles.remove}>
                <Text style={{ color: t.accent, fontSize: 15 }}>Add anyway</Text>
              </Pressable>
            )}
            {!!upload.problem && (
              <Pressable role="button" aria-label={`${upload.isDuplicate ? 'Skip' : 'Remove'} ${upload.name}`} onPress={() => uploads.remove(upload)} style={styles.remove}>
                <Text style={{ color: t.accent, fontSize: 15 }}>{upload.isDuplicate ? 'Skip' : 'Remove'}</Text>
              </Pressable>
            )}
          </View>
        ))}
      </View>
    </Screen>
  );
}

/** The third way to add something: a photo in a shop, to see what it goes with before buying it. */
function Shop({ removeBackground }: { removeBackground: boolean }) {
  const t = useTheme();
  const router = useRouter();
  const { data: considering } = useLoad<ItemSummary[]>('/api/items/considering');
  // Stays when sending fails, because the user may not be in the shop any more.
  const [photo, setPhoto] = useState<Upload>();
  const send = async (upload: Upload) => {
    setPhoto(upload);
    const id = await sendTryOut({ ...upload, removeBackground });
    setPhoto(undefined);
    router.push(`/considering/${id}`);
  };
  const start = useSubmit(async () => {
    const [first, ...others] = await (takePhoto ?? choosePhotos)();
    others.forEach(place.discard);
    if (first) await send(first);
  });
  const again = useSubmit(async () => { if (photo) await send(photo); });
  const busy = start.busy || again.busy;
  return (
    <View style={{ gap: 12, borderTopWidth: 1, borderColor: t.line, paddingTop: 20 }}>
      <Text style={{ color: t.quiet, fontSize: 15, lineHeight: 22 }}>In a shop? See what it goes with, and what you already own.</Text>
      <Button quiet label={photo && busy ? 'Sending the photo' : 'Thinking of buying'} onPress={start.submit} disabled={busy} />
      <Problem>{again.problem || start.problem}</Problem>
      {photo && !busy && <Button label="Send the photo again" onPress={again.submit} />}
      {!!considering?.length && <PageLink href="/considering" label={`Still deciding: ${countItems(considering.length)}`} />}
    </View>
  );
}

const styles = StyleSheet.create({
  column: { gap: 16, maxWidth: 460, width: '100%' },
  row: { flexDirection: 'row', alignItems: 'center', gap: 4, borderBottomWidth: 1, paddingBottom: 12 },
  remove: { padding: 12, marginRight: -12 },
});
