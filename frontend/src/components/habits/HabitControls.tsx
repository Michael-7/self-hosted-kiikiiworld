import { useState } from 'react';
import styles from './Habits.module.css';
import type { EntryValue, Habit, HabitEntry } from '../../types/habit';
import { EMPTY_ENTRY, MINUTE_OPTIONS } from '../../lib/habits';

interface HabitControlsProps {
  habit: Habit;
  entry: HabitEntry | undefined;
  onSave: (value: EntryValue) => Promise<boolean>;
}

// Render with a key per habit + date so the memo field starts from that day's memo.
export function HabitControls({ habit, entry, onSave }: HabitControlsProps) {
  const current: EntryValue = entry ? { minutes: entry.minutes, done: entry.done, memo: entry.memo } : EMPTY_ENTRY;
  const [memo, setMemo] = useState(current.memo ?? '');
  const [memoNote, setMemoNote] = useState<string | null>(null);

  const buttonClass = (active: boolean) => (active ? `${styles.button} ${styles.active}` : styles.button);

  const saveMemo = async () => {
    setMemoNote(null);
    if (await onSave({ ...current, memo: memo.trim() || null })) setMemoNote('Memo saved.');
  };

  return (
    <div className={styles.controls}>
      <div className={styles.buttons}>
        {habit.type === 'Minutes' ? (
          MINUTE_OPTIONS.map((option) => {
            const active = current.minutes === option.value;
            return (
              <button
                key={option.value}
                type="button"
                className={buttonClass(active)}
                aria-pressed={active}
                onClick={() => onSave({ ...current, minutes: active ? null : option.value })}
              >
                {option.label}
              </button>
            );
          })
        ) : (
          <button
            type="button"
            className={buttonClass(current.done)}
            aria-pressed={current.done}
            onClick={() => onSave({ ...current, done: !current.done })}
          >
            {current.done ? 'Checked' : 'Check'}
          </button>
        )}
      </div>

      {habit.memosEnabled && (
        <>
          <textarea
            className={styles.memo}
            value={memo}
            onChange={(event) => {
              setMemo(event.target.value);
              setMemoNote(null);
            }}
            maxLength={1000}
            rows={2}
            aria-label={`Memo for ${habit.name}`}
          />
          <div className={styles.buttons}>
            <button type="button" className={styles.button} onClick={saveMemo}>
              {current.memo ? 'Update memo' : 'Add memo'}
            </button>
            {memoNote && <span className={styles.note}>{memoNote}</span>}
          </div>
        </>
      )}
    </div>
  );
}
