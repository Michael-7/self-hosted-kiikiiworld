import { useCallback, useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, Navigate } from 'react-router-dom';
import styles from './Downloads.module.css';
import { useAuth } from '../../hooks/useAuth';
import { API_URL } from '../../lib/api';
import type { DownloadFormat, DownloadJob, Downloads as DownloadsData } from '../../types/download';

const POLL_INTERVAL_MS = 2000;

const FORMATS: { value: DownloadFormat; label: string }[] = [
  { value: 'Best', label: 'Video – best quality' },
  { value: 'Video1080', label: 'Video – max 1080p' },
  { value: 'Video720', label: 'Video – max 720p' },
  { value: 'AudioMp3', label: 'Audio – mp3' },
];

function isActive(job: DownloadJob) {
  return job.status === 'Queued' || job.status === 'Downloading' || job.status === 'Processing';
}

function formatSize(bytes: number) {
  const units = ['B', 'KB', 'MB', 'GB'];
  let value = bytes;
  let unit = 0;
  while (value >= 1024 && unit < units.length - 1) {
    value /= 1024;
    unit++;
  }
  return `${value.toFixed(unit === 0 ? 0 : 1)} ${units[unit]}`;
}

function fetchDownloads(): Promise<DownloadsData | null> {
  return fetch(`${API_URL}/downloads/`, { credentials: 'include' })
    .then((res) => (res.ok ? res.json() : null))
    .catch(() => null);
}

function fileUrl(name: string) {
  return `${API_URL}/downloads/files/${encodeURIComponent(name)}`;
}

export function Downloads() {
  const { status } = useAuth();
  const [url, setUrl] = useState('');
  const [format, setFormat] = useState<DownloadFormat>('Best');
  const [data, setData] = useState<DownloadsData>({ jobs: [], files: [] });
  const [submitting, setSubmitting] = useState(false);
  const [updating, setUpdating] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const refresh = useCallback(async () => {
    const downloads = await fetchDownloads();
    if (downloads) setData(downloads);
  }, []);

  useEffect(() => {
    if (status !== 'authenticated') return;

    const load = () => fetchDownloads().then((downloads) => downloads && setData(downloads));
    load();
    const timer = setInterval(load, POLL_INTERVAL_MS);
    return () => clearInterval(timer);
  }, [status]);

  if (status === 'loading') {
    return <div className={styles.page} />;
  }

  if (status === 'unauthenticated') {
    return <Navigate to="/login" replace />;
  }

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError(null);
    setNotice(null);
    setSubmitting(true);

    try {
      const res = await fetch(`${API_URL}/downloads/`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ url: url.trim(), format }),
      });

      if (!res.ok) {
        if (res.status === 401) {
          setError('Session expired. Please log in again.');
        } else {
          const problem = await res.json().catch(() => null);
          const firstError = problem?.errors && Object.values<string[]>(problem.errors)[0]?.[0];
          setError(firstError ?? 'Failed to start download.');
        }
        return;
      }

      setUrl('');
      await refresh();
    } catch {
      setError('Network error. Please try again.');
    } finally {
      setSubmitting(false);
    }
  };

  const cancelOrDismiss = async (job: DownloadJob) => {
    await fetch(`${API_URL}/downloads/jobs/${job.id}`, { method: 'DELETE', credentials: 'include' }).catch(() => null);
    await refresh();
  };

  const deleteFile = async (name: string) => {
    if (!window.confirm(`Delete "${name}" from the server?`)) return;

    const res = await fetch(fileUrl(name), { method: 'DELETE', credentials: 'include' }).catch(() => null);
    if (!res?.ok) setError('Failed to delete file.');
    await refresh();
  };

  const updateYtDlp = async () => {
    setError(null);
    setNotice(null);
    setUpdating(true);

    const res = await fetch(`${API_URL}/downloads/update-ytdlp`, { method: 'POST', credentials: 'include' }).catch(() => null);
    const body = await res?.json().catch(() => null);
    if (res?.ok) setNotice(body?.output || 'yt-dlp is up to date.');
    else setError(body?.detail ?? 'Failed to update yt-dlp.');

    setUpdating(false);
  };

  return (
    <div className={styles.page}>
      <div className={styles.content}>
        <div className={styles.header}>
          <h1 className={styles.title}>Downloads</h1>
          <Link to="/login" className={styles.back}>
            Back
          </Link>
        </div>

        <form className={styles.form} onSubmit={handleSubmit}>
          <label className={styles.field}>
            <span>Video url</span>
            <input
              type="url"
              value={url}
              onChange={(event) => setUrl(event.target.value)}
              placeholder="https://www.youtube.com/watch?v=..."
              maxLength={2000}
              required
            />
          </label>

          <label className={styles.field}>
            <span>Format</span>
            <select value={format} onChange={(event) => setFormat(event.target.value as DownloadFormat)}>
              {FORMATS.map((f) => (
                <option key={f.value} value={f.value}>
                  {f.label}
                </option>
              ))}
            </select>
          </label>

          {error && <p className={styles.error}>{error}</p>}
          {notice && <p className={styles.notice}>{notice}</p>}

          <div className={styles.formActions}>
            <button type="submit" className={styles.submit} disabled={submitting}>
              {submitting ? 'Adding…' : 'Download'}
            </button>
            <button type="button" className={styles.secondary} onClick={updateYtDlp} disabled={updating}>
              {updating ? 'Updating…' : 'Update yt-dlp'}
            </button>
          </div>
        </form>

        {data.jobs.length > 0 && (
          <section className={styles.section}>
            <h2 className={styles.sectionTitle}>Queue</h2>
            <ul className={styles.list}>
              {data.jobs.map((job) => (
                <li key={job.id} className={styles.item}>
                  <div className={styles.itemRow}>
                    <span className={styles.itemName} title={job.url}>
                      {job.title ?? job.url}
                    </span>
                    <button type="button" className={styles.linkButton} onClick={() => cancelOrDismiss(job)}>
                      {isActive(job) ? 'Cancel' : 'Dismiss'}
                    </button>
                  </div>

                  {isActive(job) && (
                    <div className={styles.progress}>
                      <div className={styles.progressBar} style={{ width: `${job.progress ?? 0}%` }} />
                    </div>
                  )}

                  <div className={styles.itemMeta}>
                    <span className={job.status === 'Failed' ? styles.error : undefined}>
                      {job.status}
                      {job.status === 'Downloading' && job.progress !== null && ` · ${job.progress.toFixed(1)}%`}
                      {job.status === 'Downloading' && job.speed && ` · ${job.speed}`}
                      {job.status === 'Downloading' && job.eta && ` · ${job.eta} left`}
                      {job.error && ` · ${job.error}`}
                    </span>
                    {job.status === 'Completed' && job.fileName && (
                      <a href={fileUrl(job.fileName)} className={styles.linkButton}>
                        Download
                      </a>
                    )}
                  </div>
                </li>
              ))}
            </ul>
          </section>
        )}

        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>Files on server</h2>
          {data.files.length === 0 ? (
            <p className={styles.empty}>Nothing downloaded yet.</p>
          ) : (
            <ul className={styles.list}>
              {data.files.map((file) => (
                <li key={file.name} className={styles.item}>
                  <div className={styles.itemRow}>
                    <span className={styles.itemName} title={file.name}>
                      {file.name}
                    </span>
                  </div>
                  <div className={styles.itemMeta}>
                    <span>
                      {formatSize(file.size)} · {new Date(file.modifiedAt).toLocaleString()}
                    </span>
                    <span className={styles.itemActions}>
                      <a href={fileUrl(file.name)} className={styles.linkButton}>
                        Download
                      </a>
                      <button type="button" className={styles.linkButton} onClick={() => deleteFile(file.name)}>
                        Delete
                      </button>
                    </span>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </div>
  );
}
