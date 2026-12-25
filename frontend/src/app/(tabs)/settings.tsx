import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import type { ServerUpdate } from '@/server/api/types.gen';
import { zChangeNameRequest, zChangePasswordRequest } from '@/server/api/zod.gen';
import { isWeb, messageOf, server, useSession } from '@/server/session';
import { useLoad } from '@/server/useLoad';
import { listKinds, listTitles } from '@/lists';
import { Choices, Switch } from '@/ui/choices';
import { Button, Field, Problem, useSubmit } from '@/ui/form';
import { PageLink } from '@/ui/pageLink';
import { Screen } from '@/ui/screen';
import { looks, setLook, useLook, useTheme } from '@/ui/theme';
import { useForm } from '@/ui/useForm';

const labels = { auto: 'Same as device', light: 'Light', dark: 'Dark' };

export default function Settings() {
  const t = useTheme();
  const look = useLook();
  const { state, logOut, removeBackgroundsByDefault, checkForUpdates } = useSession();
  const { data: update } = useLoad<ServerUpdate>('/api/updates');
  const [updateProblem, setUpdateProblem] = useState('');
  const changeUpdates = async (isOn: boolean) => {
    setUpdateProblem('');
    await checkForUpdates(isOn).catch((error) => setUpdateProblem(messageOf(error)));
  };
  const [backgroundProblem, setBackgroundProblem] = useState('');
  const changeBackgrounds = async (isOn: boolean) => {
    setBackgroundProblem('');
    await removeBackgroundsByDefault(isOn).catch((error) => setBackgroundProblem(messageOf(error)));
  };
  const { busy, problem, submit } = useSubmit(logOut);
  const [open, setOpen] = useState<'name' | 'password'>();
  const [done, setDone] = useState('');
  const show = (form: typeof open) => { setOpen(form); setDone(''); };
  const finish = (message: string) => { setOpen(undefined); setDone(message); };
  return (
    <Screen title="Settings">
      <View style={styles.section}>
        <Text role="heading" aria-level={2} style={[styles.heading, { color: t.text }]}>Look</Text>
        <Choices label="Look" options={looks.map((id) => ({ id, label: labels[id] }))} chosen={[look]} onChange={([next]) => { if (next) setLook(next); }} />
      </View>
      <View style={styles.section}>
        <Text role="heading" aria-level={2} style={[styles.heading, { color: t.text }]}>Your closet</Text>
        {listKinds.map((kind) => <PageLink key={kind} href={`/lists/${kind}`} label={listTitles[kind]} />)}
        <PageLink href="/deleted" label="Recently deleted" />
        <PageLink href="/tutorial" label="How it works" />
        {isWeb && <Export />}
      </View>
      {state.at === 'home' && (
        <View style={styles.section}>
          <Text role="heading" aria-level={2} style={[styles.heading, { color: t.text }]}>Photos</Text>
          <Switch
            label="Remove the background of new photos"
            hint="You can still change it for each photo. The original always stays."
            isOn={state.me.removeBackgroundsByDefault}
            onChange={(isOn) => { void changeBackgrounds(isOn); }}
          />
          <Problem>{backgroundProblem}</Problem>
        </View>
      )}
      <View style={styles.section}>
        <Text role="heading" aria-level={2} style={[styles.heading, { color: t.text }]}>Your server</Text>
        {update && <Detail label="Version" value={update.newer ? `${update.version} (${update.newer.version} is available)` : update.version} />}
        {state.at === 'home' && (
          <Switch
            label="Check for updates"
            hint="Your server asks GitHub for the newest version each time it starts."
            isOn={state.me.checksForUpdates}
            onChange={(isOn) => { void changeUpdates(isOn); }}
          />
        )}
        <Problem>{updateProblem}</Problem>
        {isWeb && <PageLink href="/problems" label="Problems" />}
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

/** Only on the website. A phone has no good place for a file this large. */
function Export() {
  const t = useTheme();
  const { busy, problem, submit } = useSubmit(async () => {
    // Without a login, the browser would show an error page instead of a download.
    await server.get('/api/me');
    location.assign(server.urlOf('/api/export'));
  });
  return (
    <View style={{ gap: 10, paddingTop: 8 }}>
      <Text style={{ color: t.quiet, fontSize: 15, lineHeight: 22 }}>Get one ZIP file with all your data and original photos. You can open it without this app.</Text>
      <Problem>{problem}</Problem>
      <Button quiet label="Export everything" onPress={submit} disabled={busy} />
    </View>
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
});
