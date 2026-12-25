/** How many tabs there are. */
const COUNT = 5;

/**
 * Where a swipe ends up. The position is the tab in view, so 1.4 is between the second and the third.
 * The speed is in pages per second. A fast swipe goes on, even when it was short. It never skips a tab.
 */
export function tabAfterSwipe(from: number, position: number, speed: number): number {
  'worklet';
  const to = Math.abs(speed) > 0.9 ? from + Math.sign(speed) : Math.round(position);
  return Math.max(0, Math.min(COUNT - 1, from - 1 < to ? Math.min(to, from + 1) : from - 1));
}

/** Before the first and after the last tab, the page follows the finger only a little. */
export function heldBack(position: number): number {
  'worklet';
  if (position < 0) return position * 0.25;
  return position > COUNT - 1 ? COUNT - 1 + (position - COUNT + 1) * 0.25 : position;
}
