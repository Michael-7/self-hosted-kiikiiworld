import { useState } from 'react';
import type { ChangeEvent, FormEvent } from 'react';
import { Link, Navigate } from 'react-router-dom';
import styles from './NewPost.module.css';
import { useAuth } from '../../hooks/useAuth';
import { API_URL } from '../../lib/api';

type NewPostType = 'Quote' | 'Story' | 'Photo' | 'Video' | 'Audio';

const MAX_IMAGES = 10;
const MAX_AUDIO_BYTES = 300_000_000; // must match MaxAudioBytes in MediaEndpoints

// Must match the backend's check in PostsEndpoints: privacy-enhanced embed url, 11-char video id.
const YOUTUBE_NOCOOKIE_EMBED = /^https:\/\/www\.youtube-nocookie\.com\/embed\/[A-Za-z0-9_-]{11}(\?[^\s"'<>]*)?$/;

// Local "YYYY-MM-DDTHH:mm", the format a datetime-local input expects.
function nowForDateTimeInput(): string {
  const now = new Date();
  now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
  return now.toISOString().slice(0, 16);
}

export function NewPost() {
  const { status } = useAuth();
  const [type, setType] = useState<NewPostType>('Quote');
  const [title, setTitle] = useState('');
  const [body, setBody] = useState('');
  const [images, setImages] = useState<File[]>([]);
  const [audio, setAudio] = useState<File | null>(null);
  const [videoUrl, setVideoUrl] = useState('');
  const [createdAt, setCreatedAt] = useState(nowForDateTimeInput);
  const [imageInputKey, setImageInputKey] = useState(0);
  const [audioInputKey, setAudioInputKey] = useState(0);
  const [uploadingAudio, setUploadingAudio] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState(false);

  if (status === 'loading') {
    return <div className={styles.page} />;
  }

  if (status === 'unauthenticated') {
    return <Navigate to="/login" replace />;
  }

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError(null);
    setSuccess(false);

    if (type === 'Video' && !YOUTUBE_NOCOOKIE_EMBED.test(videoUrl.trim())) {
      setError('Use a YouTube embed url like https://www.youtube-nocookie.com/embed/<video id>.');
      return;
    }

    if (type === 'Audio' && !audio) {
      setError('Choose an mp3 file.');
      return;
    }

    setSubmitting(true);

    try {
      const res = await fetch(`${API_URL}/posts/`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          type,
          title,
          body,
          videoUrl: type === 'Video' ? videoUrl.trim() : null,
          // Sent as typed (no timezone), so the post shows exactly the picked date and time.
          createdAt: createdAt || null,
        }),
      });

      if (!res.ok) {
        if (res.status === 401) {
          setError('Session expired. Please log in again.');
        } else {
          // Validation failures come back as { errors: { field: [message] } }.
          const problem = await res.json().catch(() => null);
          const firstError = problem?.errors && Object.values<string[]>(problem.errors)[0]?.[0];
          setError(firstError ?? 'Failed to create post.');
        }
        return;
      }

      const post = await res.json();

      for (const file of images) {
        const formData = new FormData();
        formData.append('file', file);

        const mediaRes = await fetch(`${API_URL}/posts/${post.id}/media`, {
          method: 'POST',
          credentials: 'include',
          body: formData,
        });

        if (!mediaRes.ok) {
          await fetch(`${API_URL}/posts/${post.id}`, { method: 'DELETE', credentials: 'include' });
          setError('Image upload failed, so the post was not created. Please try again.');
          return;
        }
      }

      if (type === 'Audio' && audio) {
        const formData = new FormData();
        formData.append('file', audio);

        setUploadingAudio(true);
        const audioRes = await fetch(`${API_URL}/posts/${post.id}/audio`, {
          method: 'POST',
          credentials: 'include',
          body: formData,
        });

        if (!audioRes.ok) {
          await fetch(`${API_URL}/posts/${post.id}`, { method: 'DELETE', credentials: 'include' });
          const message = audioRes.status === 400 ? await audioRes.text().catch(() => '') : '';
          setError(`Audio upload failed${message ? `: ${message.replace(/^"|"$/g, '')}` : ''}, so the post was not created.`);
          return;
        }
      }

      setTitle('');
      setBody('');
      setVideoUrl('');
      setCreatedAt(nowForDateTimeInput());
      setImages([]);
      setImageInputKey((key) => key + 1);
      setAudio(null);
      setAudioInputKey((key) => key + 1);
      setSuccess(true);
    } catch {
      setError('Network error. Please try again.');
    } finally {
      setSubmitting(false);
      setUploadingAudio(false);
    }
  };

  const handleImagesChange = (event: ChangeEvent<HTMLInputElement>) => {
    const files = Array.from(event.target.files ?? []);
    setError(files.length > MAX_IMAGES ? `You can attach up to ${MAX_IMAGES} images.` : null);
    setImages(files.slice(0, MAX_IMAGES));
  };

  const handleAudioChange = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0] ?? null;
    if (file && !file.name.toLowerCase().endsWith('.mp3')) {
      setError('Only mp3 files are supported.');
      setAudio(null);
      setAudioInputKey((key) => key + 1);
      return;
    }
    if (file && file.size > MAX_AUDIO_BYTES) {
      setError('Audio too large (max 300MB).');
      setAudio(null);
      setAudioInputKey((key) => key + 1);
      return;
    }
    setError(null);
    setAudio(file);
  };

  const removeImage = (index: number) => {
    setImages((current) => current.filter((_, i) => i !== index));
  };

  return (
    <div className={styles.page}>
      <form className={styles.form} onSubmit={handleSubmit}>
        <div className={styles.header}>
          <h1 className={styles.title}>New post</h1>
          <Link to="/login" className={styles.back}>
            Back
          </Link>
        </div>

        <label className={styles.field}>
          <span>Type</span>
          <select
            value={type}
            onChange={(event) => {
              const newType = event.target.value as NewPostType;
              setType(newType);
              if (newType === 'Photo' || newType === 'Video' || newType === 'Audio') {
                setBody('');
              }
              if (newType !== 'Photo') {
                setImages([]);
                setImageInputKey((key) => key + 1);
              }
              if (newType !== 'Video') {
                setVideoUrl('');
              }
              if (newType !== 'Audio') {
                setAudio(null);
                setAudioInputKey((key) => key + 1);
              }
            }}
          >
            <option value="Photo">Photo</option>
            <option value="Quote">Quote</option>
            <option value="Story">Story</option>
            <option value="Video">Video</option>
            <option value="Audio">Audio</option>
          </select>
        </label>

        <label className={styles.field}>
          <span>Title</span>
          <input type="text" value={title} onChange={(event) => setTitle(event.target.value)} maxLength={200} required />
        </label>

        <label className={styles.field}>
          <span>Date &amp; time</span>
          <input type="datetime-local" value={createdAt} onChange={(event) => setCreatedAt(event.target.value)} />
          <span className={styles.hint}>Change to backdate the post. Leave empty to use the time it's posted.</span>
        </label>

        {(type === 'Quote' || type === 'Story') && (
          <label className={styles.field}>
            <span>Body</span>
            <textarea value={body} onChange={(event) => setBody(event.target.value)} rows={10} required />
          </label>
        )}

        {type === 'Photo' && (
          <label className={styles.field}>
            <span>Images (up to {MAX_IMAGES})</span>
            <input key={imageInputKey} type="file" accept="image/*" multiple onChange={handleImagesChange} />
          </label>
        )}

        {type === 'Video' && (
          <label className={styles.field}>
            <span>YouTube embed url</span>
            <input
              type="url"
              value={videoUrl}
              onChange={(event) => setVideoUrl(event.target.value)}
              placeholder="https://www.youtube-nocookie.com/embed/..."
              maxLength={500}
              required
            />
            <span className={styles.hint}>YouTube → Share → Embed → enable privacy-enhanced mode, copy the src url.</span>
          </label>
        )}

        {type === 'Audio' && (
          <label className={styles.field}>
            <span>Mp3 file</span>
            <input key={audioInputKey} type="file" accept=".mp3,audio/mpeg" onChange={handleAudioChange} required />
          </label>
        )}

        {type === 'Photo' && images.length > 0 && (
          <ul className={styles.imageList}>
            {images.map((file, index) => (
              <li key={`${file.name}-${index}`} className={styles.imageItem}>
                <span className={styles.imageName}>{file.name}</span>
                <button type="button" className={styles.imageRemove} onClick={() => removeImage(index)}>
                  Remove
                </button>
              </li>
            ))}
          </ul>
        )}

        {error && <p className={styles.error}>{error}</p>}
        {success && <p className={styles.success}>Post created.</p>}

        <button type="submit" className={styles.submit} disabled={submitting}>
          {uploadingAudio ? 'Uploading audio…' : submitting ? 'Posting…' : 'Create post'}
        </button>
      </form>
    </div>
  );
}
