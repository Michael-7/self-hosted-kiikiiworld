export type DownloadFormat = 'Best' | 'Video1080' | 'Video720' | 'AudioMp3';

export type DownloadStatus = 'Queued' | 'Downloading' | 'Processing' | 'Completed' | 'Failed' | 'Cancelled';

export interface DownloadJob {
  id: string;
  url: string;
  format: DownloadFormat;
  status: DownloadStatus;
  progress: number | null;
  speed: string | null;
  eta: string | null;
  title: string | null;
  fileName: string | null;
  error: string | null;
  createdAt: string;
}

export interface DownloadFile {
  name: string;
  size: number;
  modifiedAt: string;
}

export interface Downloads {
  jobs: DownloadJob[];
  files: DownloadFile[];
}
