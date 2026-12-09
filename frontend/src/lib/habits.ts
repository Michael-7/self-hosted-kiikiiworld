import { API_URL } from './api';
import type { EntryValue, Habit, HabitEntry, SaveHabit } from '../types/habit';

export const WEEKS = 24;

// 45 stands for "More than 30".
export const MINUTE_OPTIONS = [
  { value: 5, label: '5 min' },
  { value: 10, label: '10 min' },
  { value: 20, label: '20 min' },
  { value: 30, label: '30 min' },
  { value: 45, label: 'More than 30' },
];

export const EMPTY_ENTRY: EntryValue = { minutes: null, done: false, memo: null };

export function isEmpty(entry: EntryValue) {
  return entry.minutes === null && !entry.done && !entry.memo;
}

// --- Dates: always local days as yyyy-MM-dd (toISOString would shift to UTC). ---

export function toDateKey(date: Date) {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

export function fromDateKey(key: string) {
  const [y, m, d] = key.split('-').map(Number);
  return new Date(y, m - 1, d);
}

function addDays(date: Date, days: number) {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
}

// Monday of the oldest week shown in the grid.
export function gridStart(todayKey: string) {
  const today = fromDateKey(todayKey);
  const mondayOffset = (today.getDay() + 6) % 7;
  return addDays(today, -mondayOffset - (WEEKS - 1) * 7);
}

// WEEKS columns of 7 days (Mon..Sun), oldest first.
export function gridDays(todayKey: string) {
  const start = gridStart(todayKey);
  return Array.from({ length: WEEKS * 7 }, (_, i) => toDateKey(addDays(start, i)));
}

export function formatDay(key: string) {
  return fromDateKey(key).toLocaleDateString(undefined, { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' });
}

export function entriesByDate(entries: HabitEntry[]) {
  return new Map(entries.map((e) => [e.date, e]));
}

// --- API ---

async function send(path: string, method: string, body?: unknown) {
  const res = await fetch(`${API_URL}${path}`, {
    method,
    credentials: 'include',
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  if (!res.ok) {
    if (res.status === 401) throw new Error('Session expired. Please log in again.');
    const problem = await res.json().catch(() => null);
    const firstError = problem?.errors && Object.values<string[]>(problem.errors)[0]?.[0];
    throw new Error(firstError ?? 'Something went wrong.');
  }
  return res.status === 204 ? null : res.json();
}

export function fetchHabits(from: string): Promise<Habit[]> {
  return send(`/habits/?from=${from}&includeArchived=true`, 'GET');
}

export function createHabit(habit: SaveHabit): Promise<Habit> {
  return send('/habits/', 'POST', habit);
}

export function updateHabit(id: number, habit: SaveHabit): Promise<Habit> {
  return send(`/habits/${id}`, 'PUT', habit);
}

export function saveEntry(habitId: number, date: string, value: EntryValue): Promise<HabitEntry | null> {
  return send(`/habits/${habitId}/entries/${date}`, 'PUT', value);
}
