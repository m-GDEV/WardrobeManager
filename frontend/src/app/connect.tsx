import { useState } from 'react';
import { useSession } from '@/server/session';
import { Button, Field, Page, Problem, useSubmit } from '@/ui/form';

export default function Connect() {
  const { connect, findServer, serverAddress } = useSession();
  const [typed, setTyped] = useState(serverAddress);
  const [unencrypted, setUnencrypted] = useState('');
  const { busy, problem, submit } = useSubmit(async () => {
    const found = await findServer(typed);
    if (found.isEncrypted) await connect(found.address);
    else setUnencrypted(found.address);
  });
  const { busy: connecting, submit: connectAnyway } = useSubmit(() => connect(unencrypted));

  if (unencrypted) {
    return (
      <Page
        title="Not encrypted"
        intro={`The connection to ${unencrypted} isn't encrypted. Anyone on the same network could read your password and see your photos. Only continue on a network you trust, such as your own at home.`}>
        <Button label="Use another address" onPress={() => setUnencrypted('')} />
        <Button quiet label="Connect anyway" onPress={connectAnyway} disabled={connecting} />
      </Page>
    );
  }
  return (
    <Page title="Your server" intro="Enter the address of your server.">
      <Field label="Server address" placeholder="wardrobe.example.com" value={typed} onChangeText={setTyped} inputMode="url" autoCapitalize="none" autoCorrect={false} onSubmitEditing={submit} />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Connecting' : 'Connect'} onPress={submit} disabled={busy || !typed.trim()} />
    </Page>
  );
}
