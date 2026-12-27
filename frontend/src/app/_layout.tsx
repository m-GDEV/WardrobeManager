import { DMSerifDisplay_400Regular, useFonts } from '@expo-google-fonts/dm-serif-display';
import { Stack, type ErrorBoundaryProps } from 'expo-router';
import { useEffect } from 'react';
import { StatusBar } from 'expo-status-bar';
import { View } from 'react-native';
import { isWeb, reports, SessionProvider, useSession } from '@/server/session';
import { Button, Page } from '@/ui/form';
import { useIsDark, useSystemColours, useTheme } from '@/ui/theme';

export default function Layout() {
  return (
    <SessionProvider>
      <Screens />
    </SessionProvider>
  );
}

/** Shows instead of an empty page when a screen breaks. Trying again starts the app over, which ends on Today. */
export function ErrorBoundary({ error, retry }: ErrorBoundaryProps) {
  useEffect(() => reports.add(error), [error]);
  return (
    <Page title="Something broke" intro="Your clothes are safe. This is a mistake in the app, and it's now in the list of problems on the website.">
      <Button label="Go to Today" onPress={retry} />
    </Page>
  );
}

function Screens() {
  const t = useTheme();
  const { state, refresh, canChangeServer, changeServer } = useSession();
  const [fontsLoaded, fontsFailed] = useFonts({ DMSerifDisplay_400Regular });

  const isDark = useIsDark();
  useSystemColours();

  if (state.at === 'starting' || !(fontsLoaded || fontsFailed)) return <View style={{ flex: 1, backgroundColor: t.page }} />;
  if (state.at === 'noAnswer') {
    return (
      <Page title="No answer" intro={state.message}>
        <Button label="Try again" onPress={refresh} />
        {canChangeServer && <Button quiet label="Change server" onPress={changeServer} />}
      </Page>
    );
  }
  if (state.at === 'appTooOld') {
    return isWeb ? (
      <Page title="Reload the page" intro="The server was updated, and this page is still the old version.">
        <Button label="Reload" onPress={() => location.reload()} />
      </Page>
    ) : (
      <Page title="Update the app" intro="This app is too old for your server. Install the newest version, then open it again.">
        <Button label="Try again" onPress={refresh} />
        <Button quiet label="Change server" onPress={changeServer} />
      </Page>
    );
  }
  if (state.at === 'serverTooOld') {
    return (
      <Page title="Update your server" intro="Your server is too old for this app. Update the server, then try again.">
        <Button label="Try again" onPress={refresh} />
        {canChangeServer && <Button quiet label="Change server" onPress={changeServer} />}
      </Page>
    );
  }
  return (
    <>
      <StatusBar style={isDark ? 'light' : 'dark'} />
      <Stack screenOptions={{ headerShown: false, contentStyle: { backgroundColor: t.page } }}>
        <Stack.Protected guard={state.at === 'home'}>
          <Stack.Screen name="(tabs)" />
          <Stack.Screen name="item/[id]/index" />
          <Stack.Screen name="item/[id]/edit" />
          <Stack.Screen name="item/[id]/matches" />
          <Stack.Screen name="outfit/new" />
          <Stack.Screen name="outfit/[id]/index" />
          <Stack.Screen name="outfit/[id]/edit" />
          <Stack.Screen name="considering/index" />
          <Stack.Screen name="considering/[id]" />
          <Stack.Screen name="week" />
          <Stack.Screen name="day/[date]/index" />
          <Stack.Screen name="day/[date]/build" />
          <Stack.Screen name="planned/[id]/index" />
          <Stack.Screen name="planned/[id]/edit" />
          <Stack.Screen name="review/index" />
          <Stack.Screen name="review/details" />
          <Stack.Screen name="deleted" />
          <Stack.Screen name="lists/[kind]" />
          <Stack.Screen name="problems" />
          <Stack.Screen name="tutorial" />
        </Stack.Protected>
        <Stack.Protected guard={state.at === 'logIn'}><Stack.Screen name="login" /></Stack.Protected>
        <Stack.Protected guard={state.at === 'setUp'}><Stack.Screen name="setup" /></Stack.Protected>
        <Stack.Protected guard={state.at === 'connect'}><Stack.Screen name="connect" /></Stack.Protected>
      </Stack>
    </>
  );
}
