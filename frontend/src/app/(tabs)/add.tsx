import { Link, useFocusEffect } from 'expo-router';
import { useCallback } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { server, isWeb } from '@/server/session';
import { Button, Problem, useSubmit } from '@/ui/form';
import { Screen } from '@/ui/screen';
import { ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';
import { uploads, useUploads } from '@/uploads';
import { choosePhotos, onDrop, takePhoto } from '@/uploads/device';

export default function Add() {
  const t = useTheme();
  const { uploads: all, sending, added, pause } = useUploads();
  const mine = all.filter((upload) => upload.server === server.address());
  const choose = useSubmit(async () => uploads.add(await choosePhotos()));
  const take = useSubmit(async () => { if (takePhoto) uploads.add(await takePhoto()); });
  useFocusEffect(useCallback(() => onDrop(uploads.add), []));

  return (
    <Screen title="Add" bar={!!pause && mine.length > 0 && <ProblemBar message={pause} retry={() => void uploads.run()} />}>
      <View style={styles.column}>
        {takePhoto && <Button label="Take a photo" onPress={take.submit} disabled={take.busy} />}
        <Button quiet={!!takePhoto} label="Choose photos" onPress={choose.submit} disabled={choose.busy} />
        {isWeb && <Text style={{ color: t.quiet, fontSize: 15 }}>You can also drop photos anywhere on this page.</Text>}
        <Problem>{take.problem || choose.problem}</Problem>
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

const styles = StyleSheet.create({
  column: { gap: 16, maxWidth: 460, width: '100%' },
  row: { flexDirection: 'row', alignItems: 'center', gap: 4, borderBottomWidth: 1, paddingBottom: 12 },
  remove: { padding: 12, marginRight: -12 },
});
