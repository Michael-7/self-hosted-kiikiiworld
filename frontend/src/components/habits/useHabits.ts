import { useCallback, useEffect, useState } from 'react';
import type { EntryValue, Habit, SaveHabit } from '../../types/habit';
import * as api from '../../lib/habits';

export function useHabits(enabled: boolean) {
  const [today, setToday] = useState(() => api.toDateKey(new Date()));
  const [habits, setHabits] = useState<Habit[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const reload = useCallback(async () => {
    const key = api.toDateKey(new Date());
    setToday(key);
    try {
      setHabits(await api.fetchHabits(api.toDateKey(api.gridStart(key))));
      setError(null);
    } catch (e) {
      setError((e as Error).message);
    }
  }, []);

  useEffect(() => {
    if (!enabled) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- initial load
    reload();

    // E-ink devices sleep a lot: refresh "today" and the data when the page comes back.
    const onVisible = () => document.visibilityState === 'visible' && reload();
    document.addEventListener('visibilitychange', onVisible);
    return () => document.removeEventListener('visibilitychange', onVisible);
  }, [enabled, reload]);

  // Optimistic: update the grid right away, roll back if the server refuses.
  const setEntry = useCallback(async (habitId: number, date: string, value: EntryValue) => {
    const apply = (list: Habit[] | null, next: EntryValue | null) =>
      list?.map((h) => {
        if (h.id !== habitId) return h;
        const others = h.entries.filter((e) => e.date !== date);
        return { ...h, entries: next && !api.isEmpty(next) ? [...others, { ...next, date }] : others };
      }) ?? null;

    let previous: EntryValue | null = null;
    setHabits((list) => {
      previous = list?.find((h) => h.id === habitId)?.entries.find((e) => e.date === date) ?? null;
      return apply(list, value);
    });
    setError(null);

    try {
      await api.saveEntry(habitId, date, value);
      return true;
    } catch (e) {
      setHabits((list) => apply(list, previous));
      setError((e as Error).message);
      return false;
    }
  }, []);

  const createHabit = useCallback(async (habit: SaveHabit) => {
    try {
      await api.createHabit(habit);
      await reload();
      return true;
    } catch (e) {
      setError((e as Error).message);
      return false;
    }
  }, [reload]);

  const updateHabit = useCallback(async (id: number, habit: SaveHabit) => {
    try {
      await api.updateHabit(id, habit);
      await reload();
      return true;
    } catch (e) {
      setError((e as Error).message);
      return false;
    }
  }, [reload]);

  return { today, habits, error, setEntry, createHabit, updateHabit };
}
