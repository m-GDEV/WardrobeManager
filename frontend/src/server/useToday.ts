import { useEffect, useState } from 'react';
import { AppState } from 'react-native';
import { dayOf, type Day } from '@/days';

/** Moves on by itself at midnight, also when the app was left open. */
export function useToday(): Day {
  const [today, setToday] = useState(() => dayOf(new Date()));
  useEffect(() => {
    const check = () => setToday(dayOf(new Date()));
    const timer = setInterval(check, 30_000);
    const opened = AppState.addEventListener('change', check);
    return () => { clearInterval(timer); opened.remove(); };
  }, []);
  return today;
}
