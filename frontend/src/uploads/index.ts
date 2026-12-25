import { useEffect, useSyncExternalStore } from 'react';
import { server } from '@/server/session';
import { onReturn, place } from './device';
import { createQueue } from './queue';

export const uploads = createQueue(place, server.address);

export const useUploads = () => useSyncExternalStore(uploads.subscribe, uploads.read, uploads.read);

/** Continues with photos that were left over, now and each time the user comes back. */
export function useUploading() {
  useEffect(() => {
    void uploads.run();
    return onReturn(() => void uploads.run());
  }, []);
}
