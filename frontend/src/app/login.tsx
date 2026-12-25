import { omit } from 'zod/mini';
import { useSession } from '@/server/session';
import { zLogInRequest } from '@/server/api/zod.gen';
import { Button, Field, Page, Problem } from '@/ui/form';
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
      {canChangeServer && <Button quiet label="Change server" onPress={changeServer} />}
    </Page>
  );
}
