import { BlurView } from 'expo-blur';
import type { ComponentRef, RefObject } from 'react';
import { StyleSheet, View } from 'react-native';
import Animated, { useAnimatedStyle, type SharedValue } from 'react-native-reanimated';
import Svg, { Defs, LinearGradient, Rect, Stop } from 'react-native-svg';
import { BAR_HEIGHT } from './layout';
import { useIsDark, useTheme } from './theme';

const PILL = 62;

/** The glass behind the tabs. It blurs what the target shows, and a clear pill follows the position of the pages. */
export function Glass({ target, position, tabWidth }: { target: RefObject<ComponentRef<typeof View> | null>; position: SharedValue<number>; tabWidth: number }) {
  const t = useTheme();
  const isDark = useIsDark();
  const rim = isDark ? 'rgba(255, 235, 220, 0.32)' : 'rgba(255, 255, 255, 0.9)';
  const pill = useAnimatedStyle(() => {
    const at = position.get();
    const between = Math.abs(at - Math.round(at)) * 2;
    // Add has its own button, so the pill hides behind it.
    const atAdd = Math.max(0, 1 - Math.abs(at - 2) * 1.6);
    return {
      opacity: 1 - atAdd,
      transform: [{ translateX: EDGE + tabWidth * (at + 0.5) - PILL / 2 }, { scaleX: (1 + between * 0.35) * (1 - atAdd * 0.6) }, { scaleY: (1 - between * 0.16) * (1 - atAdd * 0.6) }],
    };
  });
  return (
    <View style={[styles.bar, { boxShadow: `0 10px 30px rgba(0, 0, 0, ${isDark ? 0.5 : 0.3})` }]}>
      <BlurView blurTarget={target} blurMethod="dimezisBlurViewSdk31Plus" intensity={36} tint={isDark ? 'dark' : 'light'} style={styles.glass} />
      <View style={styles.glass}>
        <Svg width="100%" height="100%" aria-hidden>
          <Defs>
            <LinearGradient id="shine" x1="0" y1="0" x2="0.35" y2="1">
              <Stop offset="0" stopColor={t.field} stopOpacity={0.34} />
              <Stop offset="0.45" stopColor={t.field} stopOpacity={0.04} />
              <Stop offset="1" stopColor={t.field} stopOpacity={0.22} />
            </LinearGradient>
          </Defs>
          <Rect width="100%" height="100%" fill="url(#shine)" />
        </Svg>
      </View>
      <View style={[styles.glass, { boxShadow: `inset 0 1.5px 1px ${rim}, inset 0 -1px 1px rgba(255, 255, 255, ${isDark ? 0.1 : 0.35}), inset 0 0 12px rgba(255, 255, 255, ${isDark ? 0.06 : 0.22})` }]} />
      <Animated.View style={[styles.pill, { backgroundColor: isDark ? 'rgba(46, 37, 31, 0.55)' : 'rgba(255, 253, 248, 0.55)', boxShadow: `inset 0 1px 1px ${rim}, 0 2px 8px rgba(0, 0, 0, 0.12)` }, pill]} />
    </View>
  );
}

/** Room between the round end of the bar and the first tab. */
export const EDGE = 6;

const styles = StyleSheet.create({
  bar: { position: 'absolute', left: 0, right: 0, bottom: 0, height: BAR_HEIGHT, borderRadius: BAR_HEIGHT / 2, pointerEvents: 'none' },
  glass: { position: 'absolute', inset: 0, borderRadius: BAR_HEIGHT / 2, overflow: 'hidden' },
  pill: { position: 'absolute', top: 6, left: 0, width: PILL, height: BAR_HEIGHT - 12, borderRadius: 28 },
});
