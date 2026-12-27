import { Link, type Href } from 'expo-router';
import { Pressable, Text } from 'react-native';
import { Icon } from './drawings';
import { useTheme } from './theme';

/** A row that opens another page. */
export function PageLink({ href, label }: { href: Href; label: string }) {
  const t = useTheme();
  return (
    <Link href={href} asChild>
      <Pressable role="link" style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', borderBottomWidth: 1, paddingBottom: 12, borderColor: t.line }}>
        <Text style={{ color: t.text, fontSize: 16 }}>{label}</Text>
        <Icon name="open" colour={t.quiet} />
      </Pressable>
    </Link>
  );
}
