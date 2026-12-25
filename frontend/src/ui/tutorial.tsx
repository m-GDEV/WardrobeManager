import { useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { Drawing, type DrawingName } from './drawings';
import { Button } from './form';
import { headingFont, useTheme } from './theme';

const steps: { drawing: DrawingName; title: string; text: string }[] = [
  { drawing: 'camera', title: 'Start with photos', text: 'Press Add and take a photo, or choose many at once. Each photo becomes one item in your closet.' },
  { drawing: 'hanger', title: 'Say what they are', text: 'New clothes wait in To review, at the top of your closet. Select a few of the same kind and set their type together. You can do the rest later.' },
  { drawing: 'outfit', title: 'Plan what to wear', text: 'Today shows your outfits for today and tomorrow. Pick the clothes yourself, or press Shuffle for an idea.' },
  { drawing: 'bag', title: 'Check before you buy', text: "In a shop, press Add and then Thinking of buying. You'll see what you already own like it, and you can try it on with your own clothes." },
];

/** A few pages about how the app works, for someone who opens it for the first time. */
export function Tutorial({ done }: { done: () => void }) {
  const t = useTheme();
  const [at, setAt] = useState(0);
  const { drawing, title, text } = steps[at]!;
  const isLast = at === steps.length - 1;
  return (
    <SafeAreaView role="main" style={{ flex: 1, backgroundColor: t.page }}>
      <ScrollView contentContainerStyle={styles.page}>
        <View style={styles.step}>
          <Drawing name={drawing} />
          <Text role="heading" aria-level={1} style={{ fontFamily: headingFont, fontSize: 36, color: t.text, textAlign: 'center' }}>{title}</Text>
          <Text style={{ color: t.quiet, fontSize: 17, lineHeight: 26, textAlign: 'center' }}>{text}</Text>
        </View>
        <Text role="status" style={{ color: t.quiet, fontSize: 15, textAlign: 'center' }}>{at + 1} of {steps.length}</Text>
        <Button label={isLast ? 'Get started' : 'Next'} onPress={() => (isLast ? done() : setAt(at + 1))} />
        {!isLast && <Button quiet label="Skip" onPress={done} />}
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  page: { flexGrow: 1, justifyContent: 'center', gap: 14, padding: 24, width: '100%', maxWidth: 460, alignSelf: 'center' },
  // The same height for every step, so the buttons stay in place.
  step: { alignItems: 'center', justifyContent: 'center', gap: 16, minHeight: 360 },
});
