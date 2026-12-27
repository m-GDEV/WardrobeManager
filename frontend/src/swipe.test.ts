import { expect, test } from 'vitest';
import { heldBack, tabAfterSwipe } from './swipe';

test('a slow swipe goes to the nearest tab', () => {
  expect(tabAfterSwipe(1, 1.4, 0)).toBe(1);
  expect(tabAfterSwipe(1, 1.6, 0)).toBe(2);
  expect(tabAfterSwipe(1, 0.4, 0)).toBe(0);
});

test('a fast swipe goes on, even when it was short', () => {
  expect(tabAfterSwipe(1, 1.1, 2)).toBe(2);
  expect(tabAfterSwipe(1, 0.9, -2)).toBe(0);
  // Swiped far, and then back at the end.
  expect(tabAfterSwipe(1, 1.7, -2)).toBe(0);
});

test('a swipe never skips a tab or leaves the tabs', () => {
  expect(tabAfterSwipe(1, 3, 0)).toBe(2);
  expect(tabAfterSwipe(3, 1, 0)).toBe(2);
  expect(tabAfterSwipe(0, -0.2, -3)).toBe(0);
  expect(tabAfterSwipe(4, 4.2, 3)).toBe(4);
});

test('the ends hold the page back', () => {
  expect([heldBack(-1), heldBack(2.5), heldBack(5)]).toEqual([-0.25, 2.5, 4.25]);
});
