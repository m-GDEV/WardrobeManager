import { useState } from 'react';
import { Platform, Pressable, Text, View } from 'react-native';
import { omit } from 'zod/mini';
import { useSession } from '@/server/session';
import { zLogInRequest } from '@/server/api/zod.gen';
import { Button, Field, Page, Problem } from '@/ui/form';
import { useTheme } from '@/ui/theme';
import { useForm } from '@/ui/useForm';

const rules = omit(zLogInRequest, { useCookie: true });

export default function LogIn() {
  const { logIn, canChangeServer, changeServer } = useSession();
  const { field, submit, busy, problem } = useForm(rules, { email: '', password: '' }, ({ email, password }) => logIn(email, password));
  return (
    <Page title="Log in">
      <Field label="Email" {...field('email')} inputMode="email" autoComplete="email" autoCapitalize="none" autoCorrect={false} />
      <Field secret label="Password" {...field('password')} autoComplete="current-password" autoCapitalize="none" onSubmitEditing={submit} />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Logging in' : 'Log in'} onPress={submit} disabled={busy} />
      <ForgottenPassword />
      {canChangeServer && <Button quiet label="Change server" onPress={changeServer} />}
    </Page>
  );
}

function ForgottenPassword() {
  const t = useTheme();
  const [open, setOpen] = useState(false);
  return (
    <View style={{ gap: 10 }}>
      <Pressable role="button" aria-expanded={open} onPress={() => setOpen(!open)} style={{ paddingVertical: 10, alignSelf: 'flex-start' }}>
        <Text style={{ color: t.accent, fontSize: 15, textDecorationLine: 'underline' }}>Forgot your password?</Text>
      </Pressable>
      {open && (
        <>
          <Text style={{ color: t.quiet, fontSize: 15, lineHeight: 22 }}>
            On the computer that runs your server, open the folder with compose.yaml and run this. It shows a new password and logs out every device.
          </Text>
          <Text selectable style={{ color: t.text, backgroundColor: t.field, borderWidth: 1, borderColor: t.line, padding: 12, fontSize: 13, fontFamily: Platform.OS === 'ios' ? 'Menlo' : 'monospace' }}>
            docker compose exec app reset-password
          </Text>
        </>
      )}
    </View>
  );
}
