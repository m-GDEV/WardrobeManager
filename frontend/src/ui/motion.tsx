import { createContext, use, useEffect, type PropsWithChildren } from 'react';
import { Pressable, type PressableProps, type ViewStyle } from 'react-native';
import Animated, { Easing, useAnimatedStyle, useSharedValue, withDelay, withSequence, withSpring, withTiming, type SharedValue } from 'react-native-reanimated';

// Reanimated skips all of these when the device asks for less motion.
export const spring = { stiffness: 260, damping: 27, mass: 1 };
const bouncy = { stiffness: 420, damping: 16, mass: 0.8 };

const RISE = 900;
/** Only what fits on a screen moves. */
const RISING = 12;

/** Which tab is rising, and how far. */
export type RiseClock = { tab: SharedValue<number>; time: SharedValue<number> };
export const Rising = createContext<(RiseClock & { place: number }) | null>(null);

export function startRise({ tab, time }: RiseClock, place: number) {
  tab.set(place);
  time.set(0);
  time.set(withTiming(1, { duration: RISE, easing: Easing.linear }));
}

/** Photos that rise into place one after another when the user opens their tab. */
export function Rise({ at, children }: PropsWithChildren<{ at: number }>) {
  const clock = use(Rising);
  return clock && at < RISING ? <Riser clock={clock} at={at}>{children}</Riser> : children;
}

function Riser({ clock: { tab, time, place }, at, children }: PropsWithChildren<{ clock: NonNullable<React.ContextType<typeof Rising>>; at: number }>) {
  const style = useAnimatedStyle(() => {
    if (tab.get() !== place) return { opacity: 1, transform: [{ translateY: 0 }] };
    const part = Math.max(0, Math.min(1, (time.get() * RISE - at * 40) / 420));
    const left = (1 - part) ** 3;
    return { opacity: 1 - left, transform: [{ translateY: left * 24 }] };
  });
  return <Animated.View style={style}>{children}</Animated.View>;
}

/** Clothes that land like dealt cards. It plays when they appear. */
export function Dealt({ at, children }: PropsWithChildren<{ at: number }>) {
  const part = useSharedValue(0);
  useEffect(() => { part.set(withDelay(at * 80, withSpring(1, { stiffness: 210, damping: 19 }))); }, [part, at]);
  const style = useAnimatedStyle(() => ({
    opacity: Math.min(1, part.get() * 2),
    transform: [{ perspective: 900 }, { translateY: (1 - part.get()) * -70 }, { rotateX: `${(1 - part.get()) * 60}deg` }, { rotate: `${(1 - part.get()) * (at % 2 ? 9 : -9)}deg` }],
  }));
  return <Animated.View style={style}>{children}</Animated.View>;
}

/** A pop that plays each time it's called. */
export function usePop() {
  const scale = useSharedValue(1);
  const style = useAnimatedStyle(() => ({ transform: [{ scale: scale.get() }] }));
  return { style, pop: () => scale.set(withSequence(withTiming(0.6, { duration: 80 }), withSpring(1, bouncy))) };
}

/** Something to press that gives way a little. */
export function Springy({ children, style, contentStyle, onPressIn, onPressOut, ...rest }: PropsWithChildren<Omit<PressableProps, 'style' | 'children'> & { style?: ViewStyle; contentStyle?: ViewStyle }>) {
  const scale = useSharedValue(1);
  const pressed = useAnimatedStyle(() => ({ transform: [{ scale: scale.get() }] }));
  return (
    <Pressable
      {...rest}
      style={style}
      onPressIn={(event) => { scale.set(withSpring(0.86, bouncy)); onPressIn?.(event); }}
      onPressOut={(event) => { scale.set(withSpring(1, bouncy)); onPressOut?.(event); }}>
      <Animated.View style={[contentStyle, pressed]}>{children}</Animated.View>
    </Pressable>
  );
}
