import { Image } from 'expo-image';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, type StyleProp, type ImageStyle } from 'react-native';
import { freshToken, headersFor, serverUrl, type Photo } from './api';
import { isWeb, savedUri } from './platform';
import { heading, useTheme } from './theme';

export const Title = ({ children }: { children: string }) => (
  <Text style={{ fontFamily: heading, fontSize: 32, color: useTheme().text }}>{children}</Text>
);
export const Note = ({ children }: { children: React.ReactNode }) => (
  <Text style={{ color: useTheme().quiet, fontSize: 14, lineHeight: 20 }}>{children}</Text>
);

export function Button({ label, onPress, quiet }: { label: string; onPress: () => void; quiet?: boolean }) {
  const t = useTheme();
  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [styles.button, { borderColor: t.accent, backgroundColor: quiet ? 'transparent' : t.accent, opacity: pressed ? 0.7 : 1 }]}>
      <Text style={{ color: quiet ? t.accent : t.onAccent, fontSize: 16 }}>{label}</Text>
    </Pressable>
  );
}

/** Image views don't renew a login themselves, so a failed load gets one try with a new token. */
export function PhotoView({ photo, token, offline, style, fit = 'cover' }: {
  photo: Photo; token: string; offline: boolean; style: StyleProp<ImageStyle>; fit?: 'cover' | 'contain';
}) {
  const [renewed, setRenewed] = useState<string>();
  const [broken, setBroken] = useState(false);
  const t = useTheme();
  const source = offline
    ? { uri: savedUri(photo.id) }
    : { uri: `${serverUrl()}/api/photos/${photo.id}?small=true`, headers: isWeb ? undefined : headersFor(renewed ?? token) };
  if (broken) return <Text style={[{ color: t.accent, padding: 8 }, style as object]}>Didn't load</Text>;
  return (
    <Image
      source={source}
      style={style}
      contentFit={fit}
      cachePolicy="memory"
      recyclingKey={photo.id}
      onError={() => {
        if (offline || renewed || isWeb) setBroken(true);
        else freshToken().then(setRenewed, () => setBroken(true));
      }}
    />
  );
}

const styles = StyleSheet.create({ button: { borderWidth: 1, paddingVertical: 12, paddingHorizontal: 18, alignItems: 'center' } });
