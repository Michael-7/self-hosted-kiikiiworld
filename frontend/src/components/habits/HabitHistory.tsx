import { useState } from 'react';
import styles from './Habits.module.css';
import { useAuth } from '../../hooks/useAuth';
import { formatDay } from '../../lib/habits';
import { useHabits } from './useHabits';
import { HabitsPage } from './HabitsPage';
import { HabitGrid } from './HabitGrid';
import { HabitControls } from './HabitControls';
import { ManageHabits } from './ManageHabits';

// Tap any past square to pick a day, then use the same controls for that day.
export function HabitHistory() {
  const { status } = useAuth();
  const { today, habits, error, setEntry, createHabit, updateHabit } = useHabits(status === 'authenticated');
  const [picked, setPicked] = useState<string | null>(null);
  const selected = picked && picked <= today ? picked : today;
  const active = habits?.filter((h) => !h.archived) ?? [];

  return (
    <HabitsPage status={status} current="history" error={error}>
      <p className={styles.selectedDay}>
        Editing: <strong>{formatDay(selected)}</strong>
        {selected !== today && (
          <button type="button" className={styles.button} onClick={() => setPicked(null)}>
            Back to today
          </button>
        )}
      </p>

      {active.map((habit) => (
        <section key={habit.id} className={styles.habit}>
          <h2 className={styles.habitName}>{habit.name}</h2>
          <HabitGrid habit={habit} today={today} selected={selected} onSelect={setPicked} />
          <HabitControls
            key={`${habit.id}-${selected}`}
            habit={habit}
            entry={habit.entries.find((e) => e.date === selected)}
            onSave={(value) => setEntry(habit.id, selected, value)}
          />
        </section>
      ))}

      {habits && <ManageHabits habits={habits} onCreate={createHabit} onUpdate={updateHabit} />}
    </HabitsPage>
  );
}
