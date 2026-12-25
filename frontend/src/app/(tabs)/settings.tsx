import { Pressable, StyleSheet, Text, View, type KeyDownEvent } from 'react-native';
import { isWeb, useSession } from '@/server/session';
import { Button, Problem, useSubmit } from '@/ui/form';
import { Screen } from '@/ui/screen';
import { looks, setLook, useLook, useTheme } from '@/ui/theme';

// In a browser, the space bar should pick a choice. React Native only does that for buttons.
const pickWithSpace = isWeb && {
  onKeyDown: (event: KeyDownEvent) => {
    if (event.nativeEvent.key !== ' ') return;
    event.preventDefault();
    (event.target as unknown as HTMLElement).click();
  },
};

const labels = { auto: 'Same as device', light: 'Light', dark: 'Dark' };

export default function Settings() {
  const t = useTheme();
  const look = useLook();
  const { state, logOut } = useSession();
  const { busy, problem, submit } = useSubmit(logOut);
  return (
    <Screen title="Settings">
      <View style={styles.section}>
        <Text role="heading" aria-level={2} id="look" style={[styles.heading, { color: t.text }]}>Look</Text>
        <View role="radiogroup" aria-labelledby="look" style={styles.choices} {...pickWithSpace}>
          {looks.map((choice) => {
            const isChosen = choice === look;
            return (
              <Pressable
                key={choice}
                role="radio"
                aria-checked={isChosen}
                onPress={() => setLook(choice)}
                style={[styles.choice, { borderColor: isChosen ? t.accent : t.fieldLine, backgroundColor: isChosen ? t.accent : 'transparent' }]}>
                <Text style={{ color: isChosen ? t.onAccent : t.text, fontSize: 15 }}>{labels[choice]}</Text>
              </Pressable>
            );
          })}
        </View>
      </View>
      <View style={styles.section}>
        <Text role="heading" aria-level={2} style={[styles.heading, { color: t.text }]}>Account</Text>
        {state.at === 'home' && <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24 }}>{state.me.name}, {state.me.email}</Text>}
        <Problem>{problem}</Problem>
        <Button quiet label="Log out" onPress={submit} disabled={busy} />
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  section: { gap: 14, maxWidth: 460, marginBottom: 16 },
  heading: { fontSize: 19, fontWeight: '600' },
  choices: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
  choice: { borderWidth: 1, paddingHorizontal: 16, paddingVertical: 12 },
});
