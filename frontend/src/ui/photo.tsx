import { Image } from 'expo-image';
import { useEffect, useState } from 'react';
import { isWeb, server } from '@/server/session';
import { useTheme } from './theme';

/** A photo from the server, which only gives it out to the owner. It fills a box of 4 by 5, or with whole it fits inside. */
export function Photo({ id, size, width, label, whole }: { id: string; size: 'small' | 'large'; width: number; label: string; whole?: boolean }) {
  const t = useTheme();
  // The browser sends its cookie by itself. With headers, it would load the photo again on every visit.
  const [login, setLogin] = useState<{ headers?: Record<string, string> } | undefined>(isWeb ? {} : undefined);
  useEffect(() => {
    if (isWeb) return;
    let current = true;
    server.loginHeaders().then((headers) => { if (current) setLogin({ headers }); }, () => {});
    return () => { current = false; };
  }, []);
  return (
    <Image
      source={login && { uri: server.urlOf(`/api/photos/${id}/${size}`), ...login, cacheKey: `${id}-${size}` }}
      accessibilityLabel={label}
      contentFit={whole ? 'contain' : 'cover'}
      transition={150}
      style={{ width, height: width * 1.25, backgroundColor: t.placeholder }}
    />
  );
}
