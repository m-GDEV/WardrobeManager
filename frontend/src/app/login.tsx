import { useState } from 'react';
import { useSession } from '@/server/session';
import { Button, Field, Page, Problem, useSubmit } from '@/ui/form';

export default function LogIn() {
  const { logIn, canChangeServer, changeServer } = useSession();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const { busy, problem, submit } = useSubmit(() => logIn(email, password));
  return (
    <Page title="Log in">
      <Field label="Email" value={email} onChangeText={setEmail} inputMode="email" autoComplete="email" autoCapitalize="none" autoCorrect={false} />
      <Field secret label="Password" value={password} onChangeText={setPassword} autoComplete="current-password" autoCapitalize="none" onSubmitEditing={submit} />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Logging in' : 'Log in'} onPress={submit} disabled={busy || !email.trim() || !password} />
      {canChangeServer && <Button quiet label="Change server" onPress={changeServer} />}
    </Page>
  );
}
