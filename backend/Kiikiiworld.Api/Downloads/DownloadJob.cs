using System.Text.Json.Serialization;
using Kiikiiworld.Api.Dtos;

namespace Kiikiiworld.Api.Downloads;

[JsonConverter(typeof(JsonStringEnumConverter<DownloadFormat>))]
public enum DownloadFormat
{
    Best,
    Video1080,
    Video720,
    AudioMp3,
}

[JsonConverter(typeof(JsonStringEnumConverter<DownloadStatus>))]
public enum DownloadStatus
{
    Queued,
    Downloading,
    Processing, // merging/converting with ffmpeg after the download itself
    Completed,
    Failed,
    Cancelled,
}

// In-memory only: the job list is a progress view and is gone after a restart.
// The files themselves stay in the downloads folder.
public class DownloadJob
{
    private readonly Lock _lock = new();

    public Guid Id { get; } = Guid.NewGuid();
    public required string Url { get; init; }
    public required DownloadFormat Format { get; init; }
    public DateTime CreatedAt { get; } = DateTime.UtcNow;
    public CancellationTokenSource Cancellation { get; } = new();

    private DownloadStatus _status = DownloadStatus.Queued;
    private double? _progress;
    private string? _speed;
    private string? _eta;
    private string? _title;
    private string? _fileName;
    private string? _error;

    public DownloadStatus Status
    {
        get { lock (_lock) return _status; }
    }

    public bool IsFinished => Status is DownloadStatus.Completed or DownloadStatus.Failed or DownloadStatus.Cancelled;

    public void Update(
        DownloadStatus? status = null,
        double? progress = null,
        string? speed = null,
        string? eta = null,
        string? title = null,
        string? fileName = null,
        string? error = null)
    {
        lock (_lock)
        {
            // Once finished, a job stays finished (e.g. a late progress line after cancelling).
            if (_status is DownloadStatus.Completed or DownloadStatus.Failed or DownloadStatus.Cancelled) return;

            if (status is not null) _status = status.Value;
            if (progress is not null) _progress = progress;
            if (speed is not null) _speed = speed;
            if (eta is not null) _eta = eta;
            if (title is not null) _title = title;
            if (fileName is not null) _fileName = fileName;
            if (error is not null) _error = error;
        }
    }

    public DownloadJobDto ToDto()
    {
        lock (_lock)
        {
            return new DownloadJobDto
            {
                Id = Id,
                Url = Url,
                Format = Format,
                Status = _status,
                Progress = _progress,
                Speed = _speed,
                Eta = _eta,
                Title = _title,
                FileName = _fileName,
                Error = _error,
                CreatedAt = CreatedAt,
            };
        }
    }
}
