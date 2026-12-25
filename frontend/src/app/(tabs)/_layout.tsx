import { usePathname, useRouter } from 'expo-router';
import { TabList, Tabs, TabSlot, TabTrigger, type TabTriggerSlotProps } from 'expo-router/ui';
import { useEffect } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useSession } from '@/server/session';
import { Icon, type IconName } from '@/ui/drawings';
import { useIsWide } from '@/ui/layout';
import { headingFont, useTheme } from '@/ui/theme';
import { Tutorial } from '@/ui/tutorial';
import { uploads, useUploading } from '@/uploads';
import { onDrop } from '@/uploads/device';

const tabs = [
  { name: 'index', href: '/', label: 'Today', icon: 'today' },
  { name: 'closet', href: '/closet', label: 'Closet', icon: 'closet' },
  { name: 'add', href: '/add', label: 'Add', icon: 'add' },
  { name: 'outfits', href: '/outfits', label: 'Outfits', icon: 'outfits' },
  { name: 'settings', href: '/settings', label: 'Settings', icon: 'settings' },
] as const;

export default function TabsLayout() {
  useUploading();
  useDroppedPhotos();
  const t = useTheme();
  const isWide = useIsWide();
  const { bottom } = useSafeAreaInsets();
  const { state, finishTutorial } = useSession();
  if (state.at === 'home' && !state.me.hasSeenTutorial) return <Tutorial done={() => void finishTutorial()} />;
  return (
    <Tabs options={{ backBehavior: 'history' }} style={{ flex: 1, flexDirection: isWide ? 'row-reverse' : 'column', backgroundColor: t.page }}>
      <TabSlot style={{ flex: 1 }} />
      <TabList
        role="navigation"
        style={isWide ? [styles.menu, { borderColor: t.line }] : [styles.bar, { borderColor: t.line, paddingBottom: bottom }]}>
        {isWide && <Text style={{ fontFamily: headingFont, fontSize: 24, color: t.accent, padding: 12, marginBottom: 20 }}>Wardrobe Manager</Text>}
        {tabs.map(({ name, href, label, icon }) => (
          <TabTrigger key={name} name={name} href={href} asChild>
            <Tab label={label} icon={icon} isWide={isWide} isLast={name === 'settings'} />
          </TabTrigger>
        ))}
      </TabList>
    </Tabs>
  );
}

/** Photos can be dropped on every page with a menu. The Add page does it itself, because it has its own switch for backgrounds. */
function useDroppedPhotos() {
  const router = useRouter();
  const pathname = usePathname();
  const { state } = useSession();
  const removeBackground = state.at === 'home' && state.me.removeBackgroundsByDefault;
  const isHere = tabs.some(({ href }) => href === pathname) && pathname !== '/add';
  useEffect(() => (isHere ? onDrop((photos) => {
    uploads.add(photos.map((photo) => ({ ...photo, removeBackground })));
    router.navigate('/add');
  }) : undefined), [isHere, removeBackground, router]);
}

/** The library's own style pushes the icon and the label apart, so it's left out. */
function Tab({ label, icon, isWide, isLast, isFocused, style: _, ...link }: Omit<TabTriggerSlotProps, 'ref'> & { label: string; icon: IconName; isWide: boolean; isLast: boolean }) {
  const t = useTheme();
  const colour = isFocused ? t.accent : t.quiet;
  if (icon === 'add' && !isWide) {
    return (
      <Pressable {...link} role="link" aria-label={label} aria-current={isFocused ? 'page' : undefined} style={[styles.tab, styles.middle]}>
        <View style={[styles.add, { backgroundColor: t.accent, borderColor: isFocused ? t.text : t.accent }]}><Icon name="add" size={28} colour={t.onAccent} /></View>
      </Pressable>
    );
  }
  return (
    <Pressable {...link} role="link" aria-current={isFocused ? 'page' : undefined} style={[isWide ? styles.menuItem : styles.tab, isWide && isLast && { marginTop: 'auto' }]}>
      <Icon name={icon} colour={colour} />
      <Text style={{ color: colour, fontSize: isWide ? 17 : 13, textDecorationLine: isFocused && isWide ? 'underline' : 'none' }}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  bar: { flexDirection: 'row', borderTopWidth: 1 },
  tab: { flex: 1, alignItems: 'center', gap: 4, paddingTop: 10, paddingBottom: 8 },
  middle: { justifyContent: 'center', paddingTop: 0, paddingBottom: 0 },
  add: { width: 56, height: 46, borderWidth: 2, alignItems: 'center', justifyContent: 'center' },
  menu: { flexDirection: 'column', justifyContent: 'flex-start', alignItems: 'stretch', width: 230, padding: 20, borderRightWidth: 1 },
  menuItem: { flexDirection: 'row', alignItems: 'center', gap: 14, padding: 12 },
});
