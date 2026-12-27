import { Link, type Href } from 'expo-router';
import type { ServerUpdate } from '@/server/api/types.gen';
import { useLoad } from '@/server/useLoad';
import { Note } from './form';
import { useTheme } from './theme';

/** Only says something when there's a newer version for the server. */
export function UpdateNote() {
  const t = useTheme();
  const { data } = useLoad<ServerUpdate>('/api/updates');
  if (!data?.newer) return null;
  return (
    <Note>
      Version {data.newer.version} is available for your server.{' '}
      <Link href={data.newer.page as Href} target="_blank" style={{ color: t.accent, textDecorationLine: 'underline' }}>{"See what's new"}</Link>
    </Note>
  );
}
