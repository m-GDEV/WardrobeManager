import { DMSerifDisplay_400Regular, useFonts } from '@expo-google-fonts/dm-serif-display';
import { StatusBar } from 'expo-status-bar';
import { useCallback, useEffect, useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import { freshToken, getPhotos, LoggedOut, type Photo } from './src/api';
import { onDrop, runQueue, savedPhotos } from './src/platform';
import { ClosetScreen, LoginScreen, OutfitScreen, UploadScreen } from './src/screens';
import { useTheme } from './src/theme';

const tabs = { Closet: ClosetScreen, Outfit: OutfitScreen, Upload: UploadScreen };
type Tab = keyof typeof tabs;

export default function App() {
  const t = useTheme();
  const [fontsReady] = useFonts({ DMSerifDisplay_400Regular });
  const [state, setState] = useState<'starting' | 'login' | 'ready'>('starting');
  const [tab, setTab] = useState<Tab>('Closet');
  const [photos, setPhotos] = useState<Photo[]>([]);
  const [token, setToken] = useState('');
  const [offline, setOffline] = useState(false);

  const reload = useCallback(async () => {
    try {
      const next = await getPhotos();
      setToken(await freshToken());
      setPhotos(next);
      setOffline(false);
      setState('ready');
      void runQueue();
    } catch (error) {
      const saved = savedPhotos();
      if (error instanceof LoggedOut || !saved.length) { setState('login'); return; }
      setPhotos(saved);
      setOffline(true);
      setState('ready');
    }
  }, []);
  useEffect(() => { void reload(); }, [reload]);
  useEffect(() => onDrop(() => setTab('Upload')), []);

  const Screen = tabs[tab];
  return (
    <SafeAreaProvider>
      <StatusBar style="auto" />
      <SafeAreaView style={{ flex: 1, backgroundColor: t.page }}>
        {fontsReady && state === 'login' && <LoginScreen done={reload} />}
        {fontsReady && state === 'ready' && (
          <>
            <View style={{ flex: 1 }}><Screen photos={photos} token={token} offline={offline} reload={reload} /></View>
            <View style={{ flexDirection: 'row', borderTopWidth: 1, borderColor: t.line }}>
              {(Object.keys(tabs) as Tab[]).map((name) => (
                <Pressable key={name} accessibilityRole="tab" accessibilityState={{ selected: tab === name }} onPress={() => setTab(name)} style={{ flex: 1, padding: 16, alignItems: 'center' }}>
                  <Text style={{ color: tab === name ? t.accent : t.quiet, fontSize: 15 }}>{name}</Text>
                </Pressable>
              ))}
            </View>
          </>
        )}
      </SafeAreaView>
    </SafeAreaProvider>
  );
}
