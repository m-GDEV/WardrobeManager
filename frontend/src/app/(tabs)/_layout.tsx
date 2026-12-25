import { BlurTargetView } from 'expo-blur';
import { usePathname, useRouter } from 'expo-router';
import { TabList, Tabs, TabSlot, TabTrigger, type TabTriggerSlotProps } from 'expo-router/ui';
import { useEffect, useMemo, useRef, useState, type ComponentRef, type PropsWithChildren } from 'react';
import { Pressable, StyleSheet, Text, View, useWindowDimensions, type GestureResponderEvent } from 'react-native';
import { GestureDetector, GestureHandlerRootView, usePanGesture } from 'react-native-gesture-handler';
import Animated, { useAnimatedStyle, useSharedValue, withSpring, type SharedValue } from 'react-native-reanimated';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { scheduleOnRN } from 'react-native-worklets';
import { useSession } from '@/server/session';
import { heldBack, tabAfterSwipe } from '@/swipe';
import { Icon, type IconName } from '@/ui/drawings';
import { EDGE, Glass } from '@/ui/glassBar';
import { BAR_HEIGHT, BAR_MARGIN, BAR_RAISE, useIsWide } from '@/ui/layout';
import { Rising, Springy, spring, startRise } from '@/ui/motion';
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
  const { state, finishTutorial } = useSession();
  if (state.at === 'home' && !state.me.hasSeenTutorial) return <Tutorial done={() => void finishTutorial()} />;
  return <TabPages />;
}

/** The tabs next to each other. On a phone, swiping moves between them, and the bar floats above them. */
function TabPages() {
  const t = useTheme();
  const router = useRouter();
  const isWide = useIsWide();
  const { width } = useWindowDimensions();
  const { bottom } = useSafeAreaInsets();
  const behindBar = useRef<ComponentRef<typeof View>>(null);

  const pathname = usePathname();
  const here = tabs.findIndex(({ href }) => href === pathname);
  // Another page can be open on top of the tabs. Then this is still the tab below it.
  const [tab, setTab] = useState(Math.max(0, here));
  // At rest, only the open tab shows. While moving, its neighbours do too.
  const [isMoving, setIsMoving] = useState(false);
  const [opened, setOpened] = useState([tab]);
  if (here >= 0 && here !== tab) {
    setTab(here);
    if (!opened.includes(here)) setOpened([...opened, here]);
    setIsMoving(!isWide);
  }

  const position = useSharedValue(tab);
  useEffect(() => {
    position.set(withSpring(tab, spring, (isDone) => { if (isDone) scheduleOnRN(setIsMoving, false); }));
  }, [position, tab]);

  const start = useSharedValue(0);
  const open = (next: number) => router.navigate(tabs[next]!.href);
  const swipe = usePanGesture({
    enabled: !isWide,
    // Lists that scroll take the touch before this distance.
    activeOffsetX: [-20, 20],
    failOffsetY: [-14, 14],
    onActivate: ({ translationX }) => {
      start.set(position.get() + translationX / width);
      scheduleOnRN(setIsMoving, true);
    },
    onUpdate: ({ translationX }) => position.set(heldBack(start.get() - translationX / width)),
    onDeactivate: ({ velocityX, canceled }) => {
      // The phone takes the touch away when it's a gesture of its own, such as going back.
      const next = canceled ? tab : tabAfterSwipe(tab, position.get(), -velocityX / width);
      position.set(withSpring(next, { ...spring, velocity: -velocityX / width }, (isDone) => { if (isDone) scheduleOnRN(setIsMoving, false); }));
      if (next !== tab) scheduleOnRN(open, next);
    },
  });

  const rising = useSharedValue(-1);
  const time = useSharedValue(1);
  const clock = useMemo(() => ({ tab: rising, time }), [rising, time]);

  const barWidth = Math.min(width - 2 * BAR_MARGIN, 460);
  const tabWidth = (barWidth - 2 * EDGE) / tabs.length;
  return (
    <GestureHandlerRootView style={{ flex: 1 }}>
      <Tabs options={{ backBehavior: 'history' }} style={{ flex: 1, flexDirection: isWide ? 'row-reverse' : 'column', backgroundColor: t.page }}>
        <GestureDetector gesture={swipe} touchAction="pan-y">
          <BlurTargetView ref={behindBar} style={{ flex: 1, overflow: 'hidden', backgroundColor: t.page }}>
            {isMoving && tabs.map(({ name, label }, place) => !opened.includes(place) && <Pane key={name} place={place} position={position} isShown isOpen={false}><PageTitle>{label}</PageTitle></Pane>)}
            <TabSlot
              detachInactiveScreens={false}
              style={{ flex: 1 }}
              renderFn={(page, { isFocused, loaded }) => {
                const place = tabs.findIndex(({ name }) => name === page.route.name);
                if (!loaded && !isFocused) return null;
                return (
                  <Pane key={page.route.key} place={place} position={position} isShown={isFocused || isMoving} isOpen={isFocused}>
                    <Rising value={{ ...clock, place }}>{page.render()}</Rising>
                  </Pane>
                );
              }}
            />
          </BlurTargetView>
        </GestureDetector>
        {!isWide && <View style={[styles.floating, { width: barWidth, bottom: bottom + BAR_MARGIN }]}><Glass target={behindBar} position={position} tabWidth={tabWidth} /></View>}
        <TabList role="navigation" style={isWide ? [styles.menu, { borderColor: t.line }] : [styles.floating, styles.bar, { width: barWidth, bottom: bottom + BAR_MARGIN }]}>
          {isWide && <Text style={{ fontFamily: headingFont, fontSize: 24, color: t.accent, padding: 12, marginBottom: 20 }}>Wardrobe Manager</Text>}
          {tabs.map(({ name, href, label, icon }, place) => (
            <TabTrigger key={name} name={name} href={href} asChild>
              <Tab label={label} icon={icon} isWide={isWide} place={place} position={position} pressed={() => { if (place !== tab) startRise(clock, place); }} />
            </TabTrigger>
          ))}
        </TabList>
      </Tabs>
    </GestureHandlerRootView>
  );
}

/** One tab's page. It moves with the position, and gets a little smaller on its way out. */
function Pane({ place, position, isShown, isOpen, children }: PropsWithChildren<{ place: number; position: SharedValue<number>; isShown: boolean; isOpen: boolean }>) {
  const isWide = useIsWide();
  const { width } = useWindowDimensions();
  const moved = useAnimatedStyle(() => {
    const away = isWide ? 0 : place - position.get();
    const far = Math.min(1, Math.abs(away));
    return { opacity: 1 - far * 0.45, transform: [{ translateX: away * width }, { scale: 1 - far * 0.06 }] };
  });
  return <Animated.View aria-hidden={!isOpen} style={[StyleSheet.absoluteFill, { display: isShown ? 'flex' : 'none', pointerEvents: isOpen ? 'auto' : 'none' }, moved]}>{children}</Animated.View>;
}

/** Stands in for a page that wasn't opened yet, while the user swipes towards it. */
function PageTitle({ children }: { children: string }) {
  const t = useTheme();
  const { top } = useSafeAreaInsets();
  return <Text style={{ fontFamily: headingFont, fontSize: 40, color: t.text, padding: 20, paddingTop: top + 20 }}>{children}</Text>;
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

type TabProps = Omit<TabTriggerSlotProps, 'ref'> & { label: string; icon: IconName; isWide: boolean; place: number; position: SharedValue<number>; pressed: () => void };

/** The library's own style pushes the icon and the label apart, so it's left out. */
function Tab({ label, icon, isWide, place, position, pressed, isFocused, style: _, onPress, ...link }: TabProps) {
  const t = useTheme();
  const near = useAnimatedStyle(() => {
    const part = Math.max(0, 1 - Math.abs(place - position.get()));
    return { transform: icon === 'add' ? [{ translateY: part * -4 }, { rotate: `${part * 90}deg` }] : [{ scale: 1 + part * 0.1 }] };
  });
  const shared = { ...link, role: 'link', 'aria-label': label, 'aria-current': isFocused ? 'page' : undefined, onPress: (event: GestureResponderEvent) => { pressed(); onPress?.(event); } } as const;
  if (isWide) {
    const colour = isFocused ? t.accent : t.quiet;
    return (
      <Pressable {...shared} style={[styles.menuItem, icon === 'settings' && { marginTop: 'auto' }]}>
        <Icon name={icon} colour={colour} />
        <Text style={{ color: colour, fontSize: 17, textDecorationLine: isFocused ? 'underline' : 'none' }}>{label}</Text>
      </Pressable>
    );
  }
  const colour = isFocused || icon === 'add' ? t.accent : t.text;
  const name = <Text numberOfLines={1} style={{ color: colour, fontSize: 11, fontWeight: isFocused || icon === 'add' ? '600' : '400' }}>{label}</Text>;
  if (icon === 'add') {
    return (
      <Springy {...shared} style={styles.addTab} contentStyle={styles.tabContent}>
        <Animated.View style={[styles.add, { backgroundColor: t.accent }, near]}><Icon name="add" size={28} colour={t.onAccent} /></Animated.View>
        {name}
      </Springy>
    );
  }
  return (
    <Springy {...shared} style={styles.tab} contentStyle={styles.tabContent}>
      <Animated.View style={near}><Icon name={icon} colour={colour} width={isFocused ? 2 : 1.5} /></Animated.View>
      {name}
    </Springy>
  );
}

const styles = StyleSheet.create({
  // As high as the Add button reaches. Android doesn't pass on touches outside of it, and what's next to the button stays free.
  floating: { position: 'absolute', alignSelf: 'center', height: BAR_HEIGHT + BAR_RAISE, pointerEvents: 'box-none' },
  bar: { flexDirection: 'row', justifyContent: 'flex-start', alignItems: 'flex-end', paddingHorizontal: EDGE },
  tab: { flex: 1, height: BAR_HEIGHT, justifyContent: 'center' },
  addTab: { flex: 1, height: BAR_HEIGHT + BAR_RAISE, justifyContent: 'flex-end', paddingBottom: 9 },
  tabContent: { alignItems: 'center', gap: 3 },
  add: {
    width: 58, height: 58, borderRadius: 29, alignItems: 'center', justifyContent: 'center',
    boxShadow: '0 6px 16px rgba(0, 0, 0, 0.35), inset 0 1.5px 1px rgba(255, 255, 255, 0.55), inset 0 -5px 10px rgba(0, 0, 0, 0.18)',
  },
  menu: { flexDirection: 'column', justifyContent: 'flex-start', alignItems: 'stretch', width: 230, padding: 20, borderRightWidth: 1 },
  menuItem: { flexDirection: 'row', alignItems: 'center', gap: 14, padding: 12 },
});
