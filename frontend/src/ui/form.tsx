import { useState, type PropsWithChildren, type ReactNode } from 'react';
import { KeyboardAvoidingView, Platform, Pressable, ScrollView, StyleSheet, Text, TextInput, View, type TextInputProps } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { messageOf, reports } from '@/server/session';
import { headingFont, useTheme } from './theme';

export function Page({ title, intro, children }: PropsWithChildren<{ title: string; intro?: string }>) {
  const t = useTheme();
  return (
    <SafeAreaView role="main" style={{ flex: 1, backgroundColor: t.page }}>
      <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : 'height'}>
        <ScrollView contentContainerStyle={styles.page} keyboardShouldPersistTaps="handled">
          <View style={{ gap: 8 }}>
            <Text role="heading" aria-level={1} style={{ fontFamily: headingFont, fontSize: 40, color: t.text }}>{title}</Text>
            {!!intro && <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24 }}>{intro}</Text>}
          </View>
          {children}
        </ScrollView>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

export function Field({ label, hint, secret, problem, beside, onBlur, ...input }: TextInputProps & { label: string; hint?: string; secret?: boolean; problem?: string; /** Sits on the right of the field. */ beside?: ReactNode }) {
  const t = useTheme();
  const [focused, setFocused] = useState(false);
  const [shown, setShown] = useState(false);
  return (
    <View style={{ gap: 6 }}>
      <Text style={{ color: t.text, fontSize: 15 }}>{label}</Text>
      <View style={{ flexDirection: 'row', gap: 10 }}>
        <View style={[styles.field, { flex: 1 }, { backgroundColor: t.field, borderColor: focused || problem ? t.accent : t.fieldLine }]}>
          <TextInput
            {...input}
            aria-label={label}
            secureTextEntry={secret && !shown}
            onFocus={() => setFocused(true)}
            onBlur={(event) => { setFocused(false); onBlur?.(event); }}
            style={[styles.input, { color: t.text }]}
          />
          {secret && (
            <Pressable role="button" aria-label={shown ? 'Hide password' : 'Show password'} onPress={() => setShown(!shown)} style={styles.show}>
              <Text style={{ color: t.accent, fontSize: 15 }}>{shown ? 'Hide' : 'Show'}</Text>
            </Pressable>
          )}
        </View>
        {beside}
      </View>
      {problem ? <Problem>{problem}</Problem> : !!hint && <Text style={{ color: t.quiet, fontSize: 14 }}>{hint}</Text>}
    </View>
  );
}

export function Button({ label, onPress, quiet, disabled }: { label: string; onPress: () => void; quiet?: boolean; disabled?: boolean }) {
  const t = useTheme();
  return (
    <Pressable
      role="button"
      disabled={disabled}
      onPress={onPress}
      style={({ pressed }) => [styles.button, { borderColor: t.accent, backgroundColor: quiet ? 'transparent' : t.accent, opacity: pressed || disabled ? 0.6 : 1 }]}>
      <Text style={{ color: quiet ? t.accent : t.onAccent, fontSize: 16 }}>{label}</Text>
    </Pressable>
  );
}

/** Runs one action at a time and keeps the message when it fails. */
export function useSubmit<Given extends unknown[]>(action: (...given: Given) => Promise<void>) {
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState('');
  const submit = async (...given: Given) => {
    if (busy) return;
    setBusy(true);
    setProblem('');
    try {
      await action(...given);
    } catch (error) {
      reports.add(error);
      setProblem(messageOf(error));
    } finally {
      setBusy(false);
    }
  };
  return { busy, problem, setProblem, submit };
}

export function Note({ children }: { children: ReactNode }) {
  const t = useTheme();
  return <Text style={{ color: t.text, fontSize: 15, lineHeight: 22, borderLeftWidth: 2, borderColor: t.accent, paddingLeft: 12 }}>{children}</Text>;
}

export function Problem({ children }: { children: string }) {
  const t = useTheme();
  return children ? <Text role="alert" style={{ color: t.accent, fontSize: 15, lineHeight: 22 }}>{children}</Text> : null;
}

const styles = StyleSheet.create({
  page: { flexGrow: 1, justifyContent: 'center', gap: 22, padding: 24, width: '100%', maxWidth: 460, alignSelf: 'center' },
  field: { flexDirection: 'row', borderWidth: 1 },
  input: { flex: 1, minWidth: 0, paddingHorizontal: 14, paddingVertical: 13, fontSize: 16, outlineStyle: 'none' as 'solid', outlineWidth: 0 },
  show: { justifyContent: 'center', paddingHorizontal: 14 },
  button: { borderWidth: 1, minHeight: 50, paddingHorizontal: 20, alignItems: 'center', justifyContent: 'center' },
});
