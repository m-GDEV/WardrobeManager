import { useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import type { Problem } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { Screen } from '@/ui/screen';
import { Empty, Failed, ProblemBar } from '@/ui/states';
import { useTheme } from '@/ui/theme';

/** Only linked on the website, because it's for the person who looks after the server. */
export default function Problems() {
  const t = useTheme();
  const { data: problems, problem, load } = useLoad<Problem[]>('/api/problems');
  return (
    <Screen title="Problems" back="/settings" bar={!!problem && !!problems && <ProblemBar message={problem} retry={load} />}>
      {!problems && !!problem && <Failed message={problem} retry={load} />}
      {problems?.length === 0 && <Empty drawing="hanger" title="No problems" text="If something goes wrong in the app or on the server, it shows up here." />}
      {!!problems?.length && (
        <>
          <Text style={{ color: t.quiet, fontSize: 16, lineHeight: 24 }}>What went wrong in the app and on the server, newest first. Add the details when you report a bug. Read them first, because they can include names of files on your server.</Text>
          <View>{problems.map((one) => <Entry key={one.id} problem={one} />)}</View>
        </>
      )}
    </Screen>
  );
}

function Entry({ problem: { createdAt, severity, origin, message, details } }: { problem: Problem }) {
  const t = useTheme();
  const [isOpen, setIsOpen] = useState(false);
  const when = new Date(createdAt).toLocaleString(undefined, { day: 'numeric', month: 'short', year: 'numeric', hour: 'numeric', minute: '2-digit' });
  return (
    <View style={{ borderBottomWidth: 1, borderColor: t.line, paddingVertical: 14, gap: 6 }}>
      <Text style={{ color: severity === 'error' ? t.accent : t.quiet, fontSize: 14 }}>
        {`${{ error: 'Error', warning: 'Warning', info: 'Info' }[severity]} ${origin === 'frontend' ? 'in the app' : 'on the server'}, ${when}`}
      </Text>
      <Text selectable style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>{message}</Text>
      {!!details && (
        <Pressable role="button" aria-expanded={isOpen} onPress={() => setIsOpen(!isOpen)} style={{ paddingVertical: 6, alignSelf: 'flex-start' }}>
          <Text style={{ color: t.accent, fontSize: 15 }}>{isOpen ? 'Hide details' : 'Show details'}</Text>
        </Pressable>
      )}
      {isOpen && <Text selectable style={{ color: t.text, backgroundColor: t.placeholder, padding: 12, fontFamily: 'monospace', fontSize: 13, lineHeight: 19 }}>{details}</Text>}
    </View>
  );
}
