import { useState } from 'react';
import type { FormEvent } from 'react';
import styles from './Habits.module.css';
import type { Habit, HabitType, SaveHabit } from '../../types/habit';

interface ManageHabitsProps {
  habits: Habit[];
  onCreate: (habit: SaveHabit) => Promise<boolean>;
  onUpdate: (id: number, habit: SaveHabit) => Promise<boolean>;
}

const toSave = (h: Habit): SaveHabit => ({
  name: h.name,
  type: h.type,
  memosEnabled: h.memosEnabled,
  archived: h.archived,
  sortOrder: h.sortOrder,
});

export function ManageHabits({ habits, onCreate, onUpdate }: ManageHabitsProps) {
  const [name, setName] = useState('');
  const [type, setType] = useState<HabitType>('Minutes');
  const [memosEnabled, setMemosEnabled] = useState(false);

  const add = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (await onCreate({ name: name.trim(), type, memosEnabled, archived: false })) {
      setName('');
      setMemosEnabled(false);
    }
  };

  // Swap sort orders with the neighbour; normalise to list positions first so equal orders can't stick.
  const move = async (index: number, direction: -1 | 1) => {
    const other = index + direction;
    if (other < 0 || other >= habits.length) return;
    await onUpdate(habits[index].id, { ...toSave(habits[index]), sortOrder: other });
    await onUpdate(habits[other].id, { ...toSave(habits[other]), sortOrder: index });
  };

  return (
    <section className={styles.manage}>
      <h2 className={styles.habitName}>Manage habits</h2>

      <ul className={styles.manageList}>
        {habits.map((habit, index) => (
          <li key={`${habit.id}-${habit.name}`} className={styles.manageItem}>
            <form
              className={styles.manageRow}
              onSubmit={(event) => {
                event.preventDefault();
                const value = new FormData(event.currentTarget).get('name')?.toString().trim();
                if (value) onUpdate(habit.id, { ...toSave(habit), name: value });
              }}
            >
              <input name="name" className={styles.input} defaultValue={habit.name} maxLength={100} required aria-label="Name" />
              <button type="submit" className={styles.button}>Rename</button>
            </form>
            <div className={styles.buttons}>
              <span className={styles.note}>{habit.type === 'Minutes' ? 'Minutes' : 'Check'}</span>
              <label className={styles.toggle}>
                <input
                  type="checkbox"
                  checked={habit.memosEnabled}
                  onChange={() => onUpdate(habit.id, { ...toSave(habit), memosEnabled: !habit.memosEnabled })}
                />
                Memos
              </label>
              <label className={styles.toggle}>
                <input
                  type="checkbox"
                  checked={habit.archived}
                  onChange={() => onUpdate(habit.id, { ...toSave(habit), archived: !habit.archived })}
                />
                Archived
              </label>
              <button type="button" className={styles.button} onClick={() => move(index, -1)} disabled={index === 0}>
                Up
              </button>
              <button type="button" className={styles.button} onClick={() => move(index, 1)} disabled={index === habits.length - 1}>
                Down
              </button>
            </div>
          </li>
        ))}
      </ul>

      <form className={styles.addForm} onSubmit={add}>
        <input
          className={styles.input}
          value={name}
          onChange={(event) => setName(event.target.value)}
          placeholder="New habit"
          maxLength={100}
          required
          aria-label="New habit name"
        />
        <div className={styles.buttons}>
          <select className={styles.input} value={type} onChange={(event) => setType(event.target.value as HabitType)} aria-label="Type">
            <option value="Minutes">Minutes</option>
            <option value="Check">Check</option>
          </select>
          <label className={styles.toggle}>
            <input type="checkbox" checked={memosEnabled} onChange={(event) => setMemosEnabled(event.target.checked)} />
            Memos
          </label>
          <button type="submit" className={styles.button}>Add habit</button>
        </div>
      </form>
    </section>
  );
}
