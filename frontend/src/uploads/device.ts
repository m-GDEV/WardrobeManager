import { randomUUID } from 'expo-crypto';
import { Directory, File, Paths, UploadType } from 'expo-file-system';
import * as ImagePicker from 'expo-image-picker';
import { AppState } from 'react-native';
import { server } from '@/server/session';
import { store } from '@/server/store';
import type { Place, Upload } from './queue';

const LIST = 'uploads';

function folder() {
  const directory = new Directory(Paths.document, 'uploads');
  if (!directory.exists) directory.create({ intermediates: true });
  return directory;
}

export const place: Place = {
  read() {
    const uploads: Upload[] = JSON.parse(store.get(LIST) ?? '[]');
    // The app can close after copying a photo but before listing it.
    for (const file of folder().list()) if (!uploads.some((upload) => upload.id === file.name)) file.delete();
    return uploads;
  },
  write: (uploads) => store.set(LIST, JSON.stringify(uploads)),
  send: (upload) => server.upload(`/api/uploads/${upload.id}`, async (url, headers) => {
    const answer = await new File(folder(), upload.id).upload(url, {
      httpMethod: 'PUT',
      uploadType: UploadType.BINARY_CONTENT,
      headers: { ...headers, 'Content-Type': 'application/octet-stream' },
    });
    return new Response(answer.body, { status: answer.status });
  }),
  discard(upload) {
    const file = new File(folder(), upload.id);
    if (file.exists) file.delete();
  },
};

/** The picker hands out temporary files, so the app keeps its own copy until the server has the photo. */
async function keep(result: ImagePicker.ImagePickerResult): Promise<Upload[]> {
  const uploads: Upload[] = [];
  for (const asset of result.assets ?? []) {
    const id = randomUUID();
    await new File(asset.uri).copy(new File(folder(), id));
    uploads.push({ id, name: asset.fileName ?? 'Photo', server: server.address() });
  }
  return uploads;
}

export const choosePhotos = async () =>
  keep(await ImagePicker.launchImageLibraryAsync({ mediaTypes: ['images'], allowsMultipleSelection: true, quality: 1 }));

export const takePhoto: (() => Promise<Upload[]>) | undefined = async () => {
  const { granted } = await ImagePicker.requestCameraPermissionsAsync();
  if (!granted) throw new Error('The app may not use the camera. You can allow it in the settings of your phone.');
  return keep(await ImagePicker.launchCameraAsync({ mediaTypes: ['images'], quality: 1 }));
};

/** Android stops uploads soon after the app closes, so they continue when it opens again. */
export function onReturn(action: () => void) {
  const subscription = AppState.addEventListener('change', (state) => { if (state === 'active') action(); });
  return () => subscription.remove();
}

export const onDrop = (_: (uploads: Upload[]) => void) => () => {};
