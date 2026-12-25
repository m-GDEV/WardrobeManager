import { Link, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Drawing, type DrawingName } from './drawings';
import { Button } from './form';
import { headingFont, useTheme } from './theme';

/** A screen without anything on it yet: a drawing, what's missing, and the next step. */
export function Empty({ drawing, title, text, action }: { drawing: DrawingName; title: string; text: string; action?: { label: string; href: Href } }) {
  const t = useTheme();
  return (
    <View style={styles.empty}>
      <Drawing name={drawing} />
      <Text role="heading" aria-level={2} style={{ fontFamily: headingFont, fontSize: 28, color: t.text, textAlign: 'center' }}>{title}</Text>
      <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24, textAlign: 'center' }}>{text}</Text>
      {action && (
        <Link href={action.href} style={[styles.action, { backgroundColor: t.accent, color: t.onAccent }]}>{action.label}</Link>
      )}
    </View>
  );
}

/** Boxes where photos will appear, so nothing jumps. A quick answer never shows them, because that would only flicker. */
export function PhotoPlaceholders({ columns, size, gap }: { columns: number; size: number; gap: number }) {
  const t = useTheme();
  const [isSlow, setIsSlow] = useState(false);
  useEffect(() => {
    const timer = setTimeout(() => setIsSlow(true), 300);
    return () => clearTimeout(timer);
  }, []);
  if (!isSlow) return null;
  return (
    <View role="progressbar" aria-label="Loading" style={{ flexDirection: 'row', flexWrap: 'wrap', gap }}>
      {Array.from({ length: columns * 3 }, (_, i) => (
        <View key={i} style={{ width: size, height: size * 1.25, backgroundColor: t.placeholder }} />
      ))}
    </View>
  );
}

/** For when there is nothing to show yet. Otherwise use ProblemBar. */
export function Failed({ message, retry }: { message: string; retry: () => void }) {
  const t = useTheme();
  return (
    <View role="alert" style={styles.empty}>
      <Text role="heading" aria-level={2} style={{ fontFamily: headingFont, fontSize: 28, color: t.text, textAlign: 'center' }}>{"This didn't load"}</Text>
      <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24, textAlign: 'center' }}>{message}</Text>
      <Button label="Try again" onPress={retry} />
    </View>
  );
}

/** Sits above what was already loaded, which stays visible. */
export function ProblemBar({ message, retry }: { message: string; retry: () => void }) {
  const t = useTheme();
  return (
    <View role="alert" style={[styles.bar, { backgroundColor: t.accent }]}>
      <Text style={{ color: t.onAccent, fontSize: 15, flexShrink: 1 }}>{message}</Text>
      <Pressable role="button" onPress={retry} style={styles.retry}>
        <Text style={{ color: t.onAccent, fontSize: 15, textDecorationLine: 'underline' }}>Try again</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  empty: { flexGrow: 1, alignItems: 'center', justifyContent: 'center', gap: 14, paddingBottom: 60, maxWidth: 380, width: '100%', alignSelf: 'center' },
  action: { marginTop: 10, paddingHorizontal: 28, paddingVertical: 15, fontSize: 16 },
  bar: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 12, paddingLeft: 20 },
  retry: { paddingHorizontal: 20, paddingVertical: 14 },
});
