import { useEffect, useSyncExternalStore } from 'react';
import { Platform, useColorScheme } from 'react-native';
import * as SystemUI from 'expo-system-ui';
import { store } from '@/server/store';
import { dark, light } from './colours';

export const headingFont = 'DMSerifDisplay_400Regular';

export const looks = ['light', 'dark', 'auto'] as const;
export type Look = (typeof looks)[number];

// Saved on the device, because a phone and a computer can want different things.
const LOOK = 'look';
const listeners = new Set<() => void>();
const readLook = (): Look => looks.find((look) => look === store.get(LOOK)) ?? 'light';

export function setLook(look: Look) {
  store.set(LOOK, look);
  listeners.forEach((listener) => listener());
}

export const useLook = () => useSyncExternalStore((listener) => {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}, readLook, readLook);

export function useIsDark() {
  const device = useColorScheme();
  const look = useLook();
  return look === 'auto' ? device === 'dark' : look === 'dark';
}

export const useTheme = () => (useIsDark() ? dark : light);

/** Colours the parts the app doesn't draw itself, such as scroll bars and the space behind the keyboard. */
export function useSystemColours() {
  const isDark = useIsDark();
  const { page } = useTheme();
  useEffect(() => {
    if (Platform.OS === 'web') {
      document.documentElement.style.colorScheme = isDark ? 'dark' : 'light';
      document.body.style.backgroundColor = page;
    } else {
      void SystemUI.setBackgroundColorAsync(page);
    }
  }, [isDark, page]);
}
