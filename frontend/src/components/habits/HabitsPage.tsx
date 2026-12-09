import type { ReactNode } from 'react';
import { Link, Navigate } from 'react-router-dom';
import styles from './Habits.module.css';
import type { AuthStatus } from '../../hooks/useAuth';

interface HabitsPageProps {
  status: AuthStatus;
  current: 'today' | 'history';
  error: string | null;
  children: ReactNode;
}

// Shared shell: auth gate, title and the small nav between the two views.
export function HabitsPage({ status, current, error, children }: HabitsPageProps) {
  if (status === 'unauthenticated') return <Navigate to="/login" replace />;

  return (
    <div className={styles.page}>
      <div className={styles.content}>
        <header className={styles.header}>
          <h1 className={styles.title}>kiikiiworld</h1>
          <nav className={styles.nav}>
            {current === 'today' ? <Link to="/login/habits/history">History</Link> : <Link to="/login/habits">Today</Link>}
            <Link to="/login">Back</Link>
          </nav>
        </header>
        {error && <p className={styles.error}>{error}</p>}
        {status === 'authenticated' && children}
      </div>
    </div>
  );
}
