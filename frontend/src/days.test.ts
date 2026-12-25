import { expect, it } from 'vitest';
import { addDays, dayOf, isDay, nameOfDay, weekOf } from './days';

it('uses the clock of the device, also just before and after midnight', () => {
  expect(dayOf(new Date(2026, 11, 25, 23, 59))).toBe('2026-12-25');
  expect(dayOf(new Date(2026, 11, 26, 0, 0))).toBe('2026-12-26');
});

it('counts days across months, years and clock changes', () => {
  expect(addDays('2026-12-31', 1)).toBe('2027-01-01');
  expect(addDays('2028-03-01', -1)).toBe('2028-02-29');
  for (let day = '2026-01-01', i = 0; i < 400; i++) {
    const next = addDays(day, 1);
    expect(next > day && addDays(next, -1) === day).toBe(true);
    day = next;
  }
});

it('starts the week on the day of the region', () => {
  expect(weekOf('2026-12-25', 1)).toEqual(['2026-12-21', '2026-12-22', '2026-12-23', '2026-12-24', '2026-12-25', '2026-12-26', '2026-12-27']);
  expect(weekOf('2026-12-27', 0)[0]).toBe('2026-12-27');
  expect(weekOf('2026-12-27', 1)[6]).toBe('2026-12-27');
  expect(weekOf('2026-12-25', 6)[0]).toBe('2026-12-19');
});

it('names days the way people do', () => {
  const name = (day: string) => nameOfDay(day, '2026-12-25', 'en-GB');
  expect(['2026-12-24', '2026-12-25', '2026-12-26'].map(name)).toEqual(['Yesterday', 'Today', 'Tomorrow']);
  expect(name('2026-12-28')).toMatch(/^Monday,? 28 December$/);
  expect(name('2027-01-04')).toContain('2027');
});

it('refuses text that is not a day', () => expect(['2026-12-25', '2026-02-30', 'today', '2026-1-1'].map(isDay)).toEqual([true, false, false, false]));
