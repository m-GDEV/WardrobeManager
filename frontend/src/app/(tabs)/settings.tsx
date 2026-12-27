import { useState } from 'react';
import { Pressable, StyleSheet, Text, View, type KeyDownEvent } from 'react-native';
import { zChangeNameRequest, zChangePasswordRequest } from '@/server/api/zod.gen';
import { isWeb, server, useSession } from '@/server/session';
import { Button, Field, Problem, useSubmit } from '@/ui/form';
import { Screen } from '@/ui/screen';
import { looks, setLook, useLook, useTheme } from '@/ui/theme';
import { useForm } from '@/ui/useForm';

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
  const [open, setOpen] = useState<'name' | 'password'>();
  const [done, setDone] = useState('');
  const show = (form: typeof open) => { setOpen(form); setDone(''); };
  const finish = (message: string) => { setOpen(undefined); setDone(message); };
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
        {state.at === 'home' && (
          <>
            <Detail label="Email" value={state.me.email} />
            {open === 'name'
              ? <NameForm name={state.me.name} done={() => finish('Your name is changed.')} cancel={() => show(undefined)} />
              : <Detail label="Name" value={state.me.name} change={() => show('name')} />}
            {open === 'password'
              ? <PasswordForm done={() => finish('Your password is changed. Every other device is logged out.')} cancel={() => show(undefined)} />
              : <Detail label="Password" value="••••••••" change={() => show('password')} />}
            {!!done && <Text role="status" style={{ color: t.text, fontSize: 15, lineHeight: 22 }}>{done}</Text>}
          </>
        )}
        <Problem>{problem}</Problem>
        <Button quiet label="Log out" onPress={submit} disabled={busy} />
      </View>
    </Screen>
  );
}

function Detail({ label, value, change }: { label: string; value: string; change?: () => void }) {
  const t = useTheme();
  return (
    <View style={[styles.detail, { borderColor: t.line }]}>
      <View style={{ flex: 1, gap: 2 }}>
        <Text style={{ color: t.quiet, fontSize: 14 }}>{label}</Text>
        <Text style={{ color: t.text, fontSize: 16 }}>{value}</Text>
      </View>
      {change && (
        <Pressable role="button" aria-label={`Change ${label.toLowerCase()}`} onPress={change} style={styles.change}>
          <Text style={{ color: t.accent, fontSize: 15 }}>Change</Text>
        </Pressable>
      )}
    </View>
  );
}

type FormProps = { done: () => void; cancel: () => void };

function NameForm({ name, done, cancel }: FormProps & { name: string }) {
  const { changeName } = useSession();
  const { field, submit, busy, problem } = useForm(zChangeNameRequest, { name }, async (change) => { await changeName(change); done(); });
  return (
    <View style={styles.form}>
      <Field autoFocus label="Name" {...field('name')} autoComplete="name" onSubmitEditing={submit} />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Saving' : 'Save name'} onPress={submit} disabled={busy} />
      <Button quiet label="Cancel" onPress={cancel} />
    </View>
  );
}

function PasswordForm({ done, cancel }: FormProps) {
  const { field, submit, busy, problem } = useForm(zChangePasswordRequest, { currentPassword: '', newPassword: '' },
    async (change) => { await server.changePassword(change); done(); });
  return (
    <View style={styles.form}>
      <Field autoFocus secret label="Current password" {...field('currentPassword')} autoComplete="current-password" autoCapitalize="none" />
      <Field secret label="New password" hint="At least 8 characters. Every other device gets logged out." {...field('newPassword')} autoComplete="new-password" autoCapitalize="none" onSubmitEditing={submit} />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Saving' : 'Save password'} onPress={submit} disabled={busy} />
      <Button quiet label="Cancel" onPress={cancel} />
    </View>
  );
}

const styles = StyleSheet.create({
  detail: { flexDirection: 'row', alignItems: 'center', borderBottomWidth: 1, paddingBottom: 12 },
  change: { padding: 12, marginRight: -12 },
  form: { gap: 14, paddingVertical: 8 },
  section: { gap: 14, maxWidth: 460, marginBottom: 16 },
  heading: { fontSize: 19, fontWeight: '600' },
  choices: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
  choice: { borderWidth: 1, paddingHorizontal: 16, paddingVertical: 12 },
});
