import { useState } from 'react';
import { useSession } from '@/server/session';
import { Button, Field, Page, Problem, useSubmit } from '@/ui/form';

export default function SetUp() {
  const { setUp, canChangeServer, changeServer } = useSession();
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const { busy, problem, submit } = useSubmit(() => setUp({ name, email, password }));
  const ready = name.trim() && email.trim() && password.length >= 8;
  return (
    <Page title="Welcome" intro="Create the account for this server. There is only one, so nobody can sign up after you.">
      <Field label="Name" value={name} onChangeText={setName} autoComplete="name" maxLength={100} />
      <Field label="Email" value={email} onChangeText={setEmail} inputMode="email" autoComplete="email" autoCapitalize="none" autoCorrect={false} maxLength={256} />
      <Field secret label="Password" hint="At least 8 characters" value={password} onChangeText={setPassword} autoComplete="new-password" autoCapitalize="none" maxLength={128} onSubmitEditing={() => { if (ready) void submit(); }} />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Creating account' : 'Create account'} onPress={submit} disabled={busy || !ready} />
      {canChangeServer && <Button quiet label="Change server" onPress={changeServer} />}
    </Page>
  );
}
