import type { UploadedPhoto } from '@/server/api/types.gen';
import { place } from './device';
import type { Upload } from './queue';

/** Sends a photo of something in a shop right away, without the queue, because the user is waiting for it. Gives back the item's id. */
export async function sendTryOut(upload: Upload): Promise<string> {
  // The user may have looked at the same thing before.
  const answer = await place.send({ ...upload, isConsidering: true, allowDuplicate: true });
  place.discard(upload);
  return ((await answer.json()) as UploadedPhoto).itemId;
}
