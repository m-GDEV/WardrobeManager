import { expect, it } from 'vitest';
import { dark, light } from './colours';

/** How far apart two colours are, from 1 (the same) to 21 (black on white). The formula comes from the WCAG standard. */
function contrast(a: string, b: string) {
  const brightness = (colour: string) => {
    const [r, g, b] = [1, 3, 5].map((i) => parseInt(colour.slice(i, i + 2), 16) / 255)
      .map((c) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4)) as [number, number, number];
    return 0.2126 * r + 0.7152 * g + 0.0722 * b;
  };
  const [low, high] = [brightness(a), brightness(b)].sort((x, y) => x - y) as [number, number];
  return (high + 0.05) / (low + 0.05);
}

it.each([['light', light], ['dark', dark]])('text and field borders are easy to see in %s mode', (_, t) => {
  for (const background of [t.page, t.field]) {
    for (const text of [t.text, t.quiet, t.accent]) expect(contrast(text, background)).toBeGreaterThanOrEqual(4.5);
    expect(contrast(t.fieldLine, background)).toBeGreaterThanOrEqual(3);
  }
  expect(contrast(t.onAccent, t.accent)).toBeGreaterThanOrEqual(4.5);
});
