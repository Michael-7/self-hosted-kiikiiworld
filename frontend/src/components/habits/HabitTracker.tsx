import styles from './Habits.module.css';
import { useAuth } from '../../hooks/useAuth';
import { useHabits } from './useHabits';
import { HabitsPage } from './HabitsPage';
import { HabitGrid } from './HabitGrid';
import { HabitControls } from './HabitControls';
import { Link } from 'react-router-dom';

// Overview: every active habit, controls act on today.
export function HabitTracker() {
  const { status } = useAuth();
  const { today, habits, error, setEntry } = useHabits(status === 'authenticated');
  const active = habits?.filter((h) => !h.archived) ?? [];

  return (
    <HabitsPage status={status} current="today" error={error}>
      {habits && active.length === 0 && (
        <p className={styles.note}>
          No habits yet. <Link to="/login/habits/history">Add one under History</Link>.
        </p>
      )}
      {active.map((habit) => (
        <section key={habit.id} className={styles.habit}>
          <h2 className={styles.habitName}>{habit.name}</h2>
          <HabitGrid habit={habit} today={today} />
          <HabitControls
            key={`${habit.id}-${today}`}
            habit={habit}
            entry={habit.entries.find((e) => e.date === today)}
            onSave={(value) => setEntry(habit.id, today, value)}
          />
        </section>
      ))}
    </HabitsPage>
  );
}
