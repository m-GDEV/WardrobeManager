import { Image } from 'expo-image';
import { useEffect, useState } from 'react';
import { offline } from '@/server/offline';
import { isWeb, server } from '@/server/session';
import { useTheme } from './theme';

/** A photo from the server, which only gives it out to the owner. It fills a box of 4 by 5 unless it gets another height, or with whole it fits inside. With cutOut, it's only the clothes, without their background. */
export function Photo({ id, size, width, height = width * 1.25, label, whole, cutOut }: { id: string; size: 'small' | 'large'; width: number; height?: number; label: string; whole?: boolean; cutOut?: boolean }) {
  const t = useTheme();
  const version = cutOut ? `${size}-cutout` : size;
  // The browser sends its cookie by itself. With headers, it would load the photo again on every visit.
  const [login, setLogin] = useState<{ headers?: Record<string, string> } | undefined>(isWeb ? {} : undefined);
  useEffect(() => {
    if (isWeb) return;
    let current = true;
    server.loginHeaders().then((headers) => { if (current) setLogin({ headers }); }, () => {});
    return () => { current = false; };
  }, []);
  // Without a connection, the small photo on this phone is better than nothing.
  const [failed, setFailed] = useState('');
  const saved = size === 'small' || failed === id ? offline.photo(id, cutOut ? 'small-cutout' : 'small') : undefined;
  return (
    <Image
      source={saved ? { uri: saved } : login && { uri: server.urlOf(`/api/photos/${id}/${version}`), ...login, cacheKey: `${id}-${version}` }}
      onError={() => setFailed(id)}
      accessibilityLabel={label}
      contentFit={whole || cutOut ? 'contain' : 'cover'}
      transition={150}
      style={{ width, height, backgroundColor: cutOut ? t.cutOut : t.placeholder }}
    />
  );
}
