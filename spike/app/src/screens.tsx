import { useEffect, useRef, useState } from 'react';
import { FlatList, Pressable, ScrollView, StyleSheet, Text, TextInput, View, useWindowDimensions } from 'react-native';
import { login, serverUrl, type Photo } from './api';
import { countQueue, isWeb, onQueue, pickPhotos, runQueue, saveOffline, store } from './platform';
import { useTheme } from './theme';
import { Button, Note, PhotoView, Title } from './ui';

export type Closet = { photos: Photo[]; token: string; offline: boolean; reload: () => void };

/** Repeats the photos, so 15 of them are enough to judge a grid of 100. */
const upTo = (photos: Photo[], n: number) =>
  photos.length ? Array.from({ length: Math.max(n, photos.length) }, (_, i) => photos[i % photos.length]!) : [];

export function ClosetScreen({ photos, token, offline, reload }: Closet) {
  const { width } = useWindowDimensions();
  const [saved, setSaved] = useState('');
  const columns = Math.max(3, Math.floor(width / 190));
  const size = (width - 32 - (columns - 1) * 6) / columns;
  return (
    <FlatList
      key={columns}
      data={upTo(photos, 100)}
      numColumns={columns}
      keyExtractor={(_, i) => String(i)}
      contentContainerStyle={{ padding: 16, gap: 6 }}
      columnWrapperStyle={{ gap: 6 }}
      ListHeaderComponent={
        <View style={{ gap: 10, paddingBottom: 12 }}>
          <Title>Closet</Title>
          <Note>{offline ? 'No connection. Showing the copy saved on this phone.' : `${photos.length} photos, repeated to fill the grid`}</Note>
          <View style={styles.buttons}>
            <Button quiet label="Reload" onPress={reload} />
            {!isWeb && !offline && (
              <Button quiet label={saved || 'Save for offline'} onPress={() => {
                saveOffline(photos, (n) => setSaved(`Saved ${n} of ${photos.length}`)).catch((e) => setSaved(String(e.message ?? e)));
              }} />
            )}
          </View>
        </View>
      }
      ListEmptyComponent={<Note>Nothing here yet. Add photos on the Upload tab.</Note>}
      renderItem={({ item }) => <PhotoView photo={item} token={token} offline={offline} style={{ width: size, height: size * 1.25 }} />}
    />
  );
}

function Row({ name, height, photos, token, offline }: Closet & { name: string; height: number }) {
  const t = useTheme();
  const { width } = useWindowDimensions();
  const list = useRef<FlatList<Photo>>(null);
  const rowWidth = Math.min(width, 620);
  const card = rowWidth * 0.6;
  const index = useRef(0);
  const go = (step: number) => {
    index.current = Math.max(0, Math.min(photos.length - 1, index.current + step));
    list.current?.scrollToOffset({ offset: index.current * card, animated: true });
  };
  return (
    <View style={{ width: rowWidth, height, alignSelf: 'center', borderBottomWidth: StyleSheet.hairlineWidth, borderColor: t.line }}>
      <FlatList
        ref={list}
        horizontal
        data={photos}
        keyExtractor={(photo) => photo.id}
        showsHorizontalScrollIndicator={false}
        snapToInterval={card}
        decelerationRate="fast"
        disableIntervalMomentum
        getItemLayout={(_, i) => ({ length: card, offset: card * i, index: i })}
        contentContainerStyle={{ paddingHorizontal: (rowWidth - card) / 2 }}
        onScroll={(event) => { index.current = Math.round(event.nativeEvent.contentOffset.x / card); }}
        scrollEventThrottle={32}
        renderItem={({ item }) => (
          <PhotoView photo={item} token={token} offline={offline} fit="contain" style={{ width: card, height: height - 1 }} />
        )}
      />
      {isWeb && ([[-1, '‹', 'Previous'], [1, '›', 'Next']] as const).map(([step, sign, word]) => (
        <Pressable key={sign} accessibilityRole="button" accessibilityLabel={`${word} ${name}`} onPress={() => go(step)}
          style={[styles.arrow, step < 0 ? { left: 0 } : { right: 0 }]}>
          <Text style={{ fontSize: 34, color: t.accent }}>{sign}</Text>
        </Pressable>
      ))}
    </View>
  );
}

export function OutfitScreen(closet: Closet) {
  const [room, setRoom] = useState(0);
  const half = Math.ceil(closet.photos.length / 2);
  return (
    <View style={{ flex: 1 }}>
      <View style={{ padding: 16, paddingBottom: 6 }}>
        <Title>Outfit</Title>
        <Note>Swipe each row. Would you pick an outfit from this screen?</Note>
      </View>
      <View style={{ flex: 1 }} onLayout={(event) => setRoom(event.nativeEvent.layout.height)}>
        {room > 0 && closet.photos.length > 1 && (
          <>
            <Row {...closet} name="top" photos={closet.photos.slice(0, half)} height={room * 0.38} />
            <Row {...closet} name="bottom" photos={closet.photos.slice(half)} height={room * 0.38} />
            <Row {...closet} name="shoe" photos={[...closet.photos].reverse()} height={room * 0.24} />
          </>
        )}
      </View>
    </View>
  );
}

export function UploadScreen({ reload }: Closet) {
  const [count, setCount] = useState(countQueue);
  useEffect(() => onQueue(setCount), []);
  useEffect(() => { reload(); }, [reload, count.done]);
  return (
    <ScrollView contentContainerStyle={styles.form}>
      <Title>Upload</Title>
      <Note>{isWeb ? 'Choose photos, or drop them anywhere on this page.' : 'Pick 20 photos, then force-stop the app halfway. After reopening it should continue by itself.'}</Note>
      <Button label="Choose photos" onPress={() => { void pickPhotos(); }} />
      <Title>{`${count.waiting} waiting, ${count.done} done, ${count.failed} failed`}</Title>
      <Note>{count.note}</Note>
      {count.waiting > 0 && <Button quiet label="Continue now" onPress={() => { void runQueue(); }} />}
    </ScrollView>
  );
}

export function LoginScreen({ done }: { done: () => void }) {
  const t = useTheme();
  const [server, setServer] = useState(serverUrl() || 'http://');
  const [password, setPassword] = useState('');
  const [problem, setProblem] = useState('');
  const field = [styles.field, { color: t.text, borderColor: t.line, backgroundColor: t.card }];
  const submit = async () => {
    setProblem('');
    store.set('server', server.trim().replace(/\/+$/, ''));
    try { await login(password); done(); } catch (error) { setProblem(error instanceof Error ? error.message : String(error)); }
  };
  return (
    <ScrollView contentContainerStyle={styles.form} keyboardShouldPersistTaps="handled">
      <Title>Log in</Title>
      {!isWeb && (
        <>
          <Note>Server address</Note>
          <TextInput accessibilityLabel="Server address" style={field} value={server} onChangeText={setServer} autoCapitalize="none" autoCorrect={false} inputMode="url" />
          {server.startsWith('http://') && server.length > 7 && <Note>This address isn't encrypted. Others on the network can read your password and photos.</Note>}
        </>
      )}
      <Note>Password</Note>
      <TextInput accessibilityLabel="Password" style={field} value={password} onChangeText={setPassword} secureTextEntry autoCapitalize="none" onSubmitEditing={submit} />
      <Button label="Log in" onPress={submit} />
      {!!problem && <Text style={{ color: t.accent }}>{problem}</Text>}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  buttons: { flexDirection: 'row', gap: 8 },
  form: { padding: 16, gap: 14, width: '100%', maxWidth: 520, alignSelf: 'center' },
  field: { borderWidth: 1, padding: 12, fontSize: 16 },
  arrow: { position: 'absolute', top: 0, bottom: 0, width: 48, alignItems: 'center', justifyContent: 'center' },
});
