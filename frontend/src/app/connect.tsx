import { useState } from 'react';
import { useSession } from '@/server/session';
import { Button, Field, Page, Problem, useSubmit } from '@/ui/form';

export default function Connect() {
  const { connect, serverAddress } = useSession();
  const [address, setAddress] = useState(serverAddress);
  const { busy, problem, submit } = useSubmit(() => connect(address));
  return (
    <Page title="Your server" intro="Enter the address of your server.">
      <Field label="Server address" placeholder="https://wardrobe.example.com" value={address} onChangeText={setAddress} inputMode="url" autoCapitalize="none" autoCorrect={false} onSubmitEditing={submit} />
      <Problem>{problem}</Problem>
      <Button label={busy ? 'Connecting' : 'Connect'} onPress={submit} disabled={busy || !address.trim()} />
    </Page>
  );
}
