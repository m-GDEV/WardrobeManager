/** A day by the user's own clock, like 2026-12-25. It has no time and no time zone, so it's the same day everywhere. */
export type Day = string;

const two = (value: number) => String(value).padStart(2, '0');
export const dayOf = (date: Date): Day => `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`;

/** At noon, because a clock change at night would otherwise move it to another day. */
function dateOf(day: Day) {
  const [year, month, date] = day.split('-').map(Number);
  return new Date(year!, month! - 1, date, 12);
}

export const isDay = (text: string) => /^\d{4}-\d\d-\d\d$/.test(text) && dayOf(dateOf(text)) === text;

export function addDays(day: Day, count: number): Day {
  const date = dateOf(day);
  date.setDate(date.getDate() + count);
  return dayOf(date);
}

/** The seven days of the week around a day. The first weekday is 0 for Sunday, 1 for Monday, and so on. */
export function weekOf(day: Day, firstWeekday: number): Day[] {
  const first = addDays(day, -((dateOf(day).getDay() - firstWeekday + 7) % 7));
  return Array.from({ length: 7 }, (_, i) => addDays(first, i));
}

/** Today, Tomorrow, Yesterday, or a date like Friday 25 December. The year is only there when it's a different one. */
export function nameOfDay(day: Day, today: Day, locale?: string): string {
  if (day === today) return 'Today';
  if (day === addDays(today, 1)) return 'Tomorrow';
  if (day === addDays(today, -1)) return 'Yesterday';
  return dateOf(day).toLocaleDateString(locale, { weekday: 'long', day: 'numeric', month: 'long', ...(day.slice(0, 4) !== today.slice(0, 4) && { year: 'numeric' }) });
}

export const shortDate = (day: Day, locale?: string) => dateOf(day).toLocaleDateString(locale, { day: 'numeric', month: 'short' });
