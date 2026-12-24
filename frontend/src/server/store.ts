import Storage from 'expo-sqlite/kv-store';
import type { Store } from './client';

export const store: Store = {
  get: (key) => Storage.getItemSync(key),
  set: (key, value) => Storage.setItemSync(key, value),
  remove: (key) => { Storage.removeItemSync(key); },
};
