import { isWeb, useSession } from '@/server/session';
import { Button, Note, Page, Problem, useSubmit } from '@/ui/form';

export default function Home() {
  const { state, logOut } = useSession();
  const { busy, problem, submit } = useSubmit(logOut);
  if (state.at !== 'home') return null;
  return (
    <Page title={`Hello, ${state.me.name}`} intro={`You are logged in as ${state.me.email}. Your closet comes next.`}>
      {state.isUpdateAvailable && <Note>{isWeb ? 'A newer version is ready. Reload the page to get it.' : 'A newer version of the app is available.'}</Note>}
      <Problem>{problem}</Problem>
      <Button quiet label="Log out" onPress={submit} disabled={busy} />
    </Page>
  );
}
