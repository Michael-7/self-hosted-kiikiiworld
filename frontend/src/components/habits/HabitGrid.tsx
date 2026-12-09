import { useLayoutEffect, useRef } from 'react';
import styles from './Habits.module.css';
import type { Habit, HabitEntry } from '../../types/habit';
import { entriesByDate, formatDay, gridDays } from '../../lib/habits';

interface HabitGridProps {
  habit: Habit;
  today: string;
  selected?: string;
  onSelect?: (date: string) => void;
}

function shade(habit: Habit, entry: HabitEntry | undefined) {
  if (!entry) return '';
  if (habit.type === 'Check') return entry.done ? styles.shade30 : '';
  if (entry.minutes === null) return '';
  if (entry.minutes <= 5) return styles.shade5;
  if (entry.minutes <= 10) return styles.shade10;
  if (entry.minutes <= 20) return styles.shade20;
  if (entry.minutes <= 30) return styles.shade30;
  return styles.shadeMore;
}

function describe(habit: Habit, entry: HabitEntry | undefined) {
  if (!entry) return 'nothing';
  if (habit.type === 'Check') return entry.done ? 'done' : 'not done';
  if (entry.minutes === null) return 'no minutes';
  return entry.minutes > 30 ? 'more than 30 min' : `${entry.minutes} min`;
}

// 7 rows (Mon..Sun) by 24 week columns, newest week on the right.
export function HabitGrid({ habit, today, selected, onSelect }: HabitGridProps) {
  const entries = entriesByDate(habit.entries);
  const scrollRef = useRef<HTMLDivElement>(null);

  // On narrow screens the grid scrolls sideways; start at the right end so the newest weeks show.
  useLayoutEffect(() => {
    const el = scrollRef.current;
    if (el) el.scrollLeft = el.scrollWidth;
  }, [today]);

  return (
    <div ref={scrollRef} className={styles.gridScroll}>
      <div className={styles.grid}>
        {gridDays(today).map((date) => {
          const entry = entries.get(date);
          const future = date > today;
          const className = [
            styles.cell,
            future ? styles.future : shade(habit, entry),
            date === selected ? styles.selected : '',
          ].join(' ');

          if (onSelect && !future) {
            return (
              <button
                key={date}
                type="button"
                className={className}
                onClick={() => onSelect(date)}
                aria-label={`${formatDay(date)}: ${describe(habit, entry)}`}
                aria-pressed={date === selected}
              />
            );
          }

          return <span key={date} className={className} title={future ? undefined : `${formatDay(date)}: ${describe(habit, entry)}`} />;
        })}
      </div>
    </div>
  );
}
