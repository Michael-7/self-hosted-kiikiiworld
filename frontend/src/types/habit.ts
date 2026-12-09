export type HabitType = 'Minutes' | 'Check';

export interface HabitEntry {
  date: string; // yyyy-MM-dd, local day
  minutes: number | null;
  done: boolean;
  memo: string | null;
}

export interface Habit {
  id: number;
  name: string;
  type: HabitType;
  memosEnabled: boolean;
  sortOrder: number;
  archived: boolean;
  entries: HabitEntry[];
}

export interface SaveHabit {
  name: string;
  type: HabitType;
  memosEnabled: boolean;
  archived: boolean;
  sortOrder?: number;
}

export type EntryValue = Omit<HabitEntry, 'date'>;
