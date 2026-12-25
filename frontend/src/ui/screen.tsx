import { Link, useFocusEffect } from 'expo-router';
import { useCallback, type PropsWithChildren, type ReactElement } from 'react';
import { Platform, ScrollView, StyleSheet, Text, View, type RefreshControlProps } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { Icon } from './drawings';
import { useIsWide } from './layout';
import { headingFont, useTheme } from './theme';

/** Every page behind the login: a big title on top, and room for a bar above it. */
export function Screen({ title, bar, refreshControl, children }: PropsWithChildren<{ title: string; bar?: ReactElement | false; refreshControl?: ReactElement<RefreshControlProps> }>) {
  const t = useTheme();
  const isWide = useIsWide();
  const { top } = useSafeAreaInsets();
  useFocusEffect(useCallback(() => { if (Platform.OS === 'web') document.title = `${title} - Wardrobe Manager`; }, [title]));
  return (
    <View role="main" style={{ flex: 1, backgroundColor: t.page, paddingTop: top }}>
      {bar}
      <ScrollView contentContainerStyle={[styles.content, isWide && styles.wide]} refreshControl={refreshControl} keyboardShouldPersistTaps="handled">
        <View style={styles.top}>
          <Text role="heading" aria-level={1} style={{ fontFamily: headingFont, fontSize: isWide ? 48 : 40, color: t.text }}>{title}</Text>
          {!isWide && title !== 'Settings' && (
            <Link href="/settings" aria-label="Settings" style={styles.settings}><Icon name="settings" colour={t.text} /></Link>
          )}
        </View>
        {children}
      </ScrollView>
    </View>
  );
}

const styles = StyleSheet.create({
  content: { flexGrow: 1, padding: 20, gap: 20 },
  wide: { padding: 40, gap: 28, width: '100%', maxWidth: 1200 },
  top: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  settings: { padding: 12, marginRight: -12 },
});
