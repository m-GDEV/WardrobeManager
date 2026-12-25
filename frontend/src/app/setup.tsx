import { useSession } from '@/server/session';
import { zSetUpRequest } from '@/server/api/zod.gen';
import { Button, Field, Page, Problem } from '@/ui/form';
import { useForm } from '@/ui/useForm';

export default function SetUp() {
  const { setUp, canChangeServer, changeServer } = useSession();
  const { field, submit, busy, problem } = useForm(zSetUpRequest, { name: '', email: '', password: '' }, setUp);
  return (
    <Page title="Welcome" intro="Create the account for this server. There is only one, so nobody can sign up after you.">
      <Field label="Name" {...field('name')} autoComplete="name" />
      <Field label="Email" {...field('email')} inputMode="email" autoComplete="email" autoCapitalize="none" autoCorrect={false} />
      <Field secret label="Password" hint="At least 8 characters" {...field('password')} autoComplete="new-password" autoCapitalize="none" onSubmitEditing={submit} />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Creating account' : 'Create account'} onPress={submit} disabled={busy} />
      {canChangeServer && <Button quiet label="Change server" onPress={changeServer} />}
    </Page>
  );
}
