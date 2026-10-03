using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;
using Kiikiiworld.Api.Options;
using Microsoft.Extensions.Options;

namespace Kiikiiworld.Api.Downloads;

// Runs yt-dlp for queued jobs, one at a time, and keeps their progress for the admin page.
public class DownloadQueue(IOptions<DownloadOptions> options, ILogger<DownloadQueue> logger) : BackgroundService
{
    private const int MaxJobsKept = 50;
    private const string ProgressPrefix = "[progress] ";
    private const string TitlePrefix = "[title] ";
    private const string FilePrefix = "[file] ";

    private readonly DownloadOptions _options = options.Value;
    private readonly Channel<DownloadJob> _channel = Channel.CreateUnbounded<DownloadJob>();
    private readonly ConcurrentDictionary<Guid, DownloadJob> _jobs = new();
    // Shared by downloads and `yt-dlp -U`, so the binary is never replaced mid-download.
    private readonly SemaphoreSlim _ytDlpLock = new(1, 1);

    public IEnumerable<DownloadJob> Jobs => _jobs.Values.OrderByDescending(j => j.CreatedAt);

    public DownloadJob Enqueue(string url, DownloadFormat format)
    {
        var job = new DownloadJob { Url = url, Format = format };
        _jobs[job.Id] = job;
        _channel.Writer.TryWrite(job);
        PruneFinishedJobs();
        return job;
    }

    // Cancels a queued/running job, or removes a finished one from the list.
    public bool CancelOrRemove(Guid id)
    {
        if (!_jobs.TryGetValue(id, out var job)) return false;

        if (job.IsFinished)
        {
            _jobs.TryRemove(id, out _);
        }
        else
        {
            job.Update(status: DownloadStatus.Cancelled);
            job.Cancellation.Cancel();
        }

        return true;
    }

    public async Task<(bool Success, string Output)> UpdateYtDlpAsync(CancellationToken cancellationToken)
    {
        await _ytDlpLock.WaitAsync(cancellationToken);
        try
        {
            var psi = CreateStartInfo();
            psi.ArgumentList.Add("-U");

            using var process = Process.Start(psi)!;
            var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            var output = ((await stdout) + (await stderr)).Trim();
            return (process.ExitCode == 0, output);
        }
        catch (Win32Exception)
        {
            return (false, $"yt-dlp not found at '{_options.YtDlpPath}'.");
        }
        finally
        {
            _ytDlpLock.Release();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Directory.CreateDirectory(_options.Dir);
        Directory.CreateDirectory(_options.TempDir);

        if (_options.AutoUpdate)
        {
            var (success, output) = await UpdateYtDlpAsync(stoppingToken);
            if (success) logger.LogInformation("yt-dlp update: {Output}", output);
            else logger.LogWarning("yt-dlp update failed: {Output}", output);
        }

        await foreach (var job in _channel.Reader.ReadAllAsync(stoppingToken))
        {
            if (job.IsFinished) continue; // cancelled while queued

            await _ytDlpLock.WaitAsync(stoppingToken);
            try
            {
                await RunJobAsync(job, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Download {Id} crashed", job.Id);
                job.Update(status: DownloadStatus.Failed, error: "Unexpected error, see server logs.");
            }
            finally
            {
                _ytDlpLock.Release();
            }
        }
    }

    private async Task RunJobAsync(DownloadJob job, CancellationToken stoppingToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, job.Cancellation.Token);
        var token = cts.Token;

        // Per-job temp folder, so a cancelled or failed download's leftovers are easy to clean up.
        var jobTempDir = Path.Combine(_options.TempDir, job.Id.ToString("N"));
        Directory.CreateDirectory(jobTempDir);

        var psi = CreateStartInfo();
        foreach (var arg in BuildArguments(job, jobTempDir)) psi.ArgumentList.Add(arg);

        job.Update(status: DownloadStatus.Downloading);

        Process process;
        try
        {
            process = Process.Start(psi)!;
        }
        catch (Win32Exception)
        {
            job.Update(status: DownloadStatus.Failed, error: $"yt-dlp not found at '{_options.YtDlpPath}'.");
            TryDeleteDirectory(jobTempDir);
            return;
        }

        string? finalPath = null;
        string? lastError = null;
        string? lastStderr = null;
        int exitCode;

        using (process)
        using (token.Register(() => TryKill(process)))
        {
            var stdoutTask = ReadLinesAsync(process.StandardOutput, line =>
            {
                if (line.StartsWith(FilePrefix)) finalPath = line[FilePrefix.Length..].Trim();
                else HandleOutputLine(job, line);
            });
            var stderrTask = ReadLinesAsync(process.StandardError, line =>
            {
                if (line.StartsWith("ERROR:")) lastError = line["ERROR:".Length..].Trim();
                else if (!string.IsNullOrWhiteSpace(line) && !line.StartsWith("WARNING:")) lastStderr = line.Trim();
                HandleOutputLine(job, line); // progress can land on stderr in quiet mode
            });

            await Task.WhenAll(stdoutTask, stderrTask);
            await process.WaitForExitAsync(CancellationToken.None);
            exitCode = process.ExitCode;
        }

        TryDeleteDirectory(jobTempDir);

        if (job.Cancellation.IsCancellationRequested)
        {
            job.Update(status: DownloadStatus.Cancelled);
            return;
        }
        stoppingToken.ThrowIfCancellationRequested();

        if (exitCode != 0 || finalPath is null || !File.Exists(finalPath))
        {
            job.Update(status: DownloadStatus.Failed, error: lastError ?? lastStderr ?? $"yt-dlp exited with code {exitCode}.");
            return;
        }

        // The container runs as root; make sure samba users can still edit/delete the file.
        if (!OperatingSystem.IsWindows())
        {
            try
            {
                File.SetUnixFileMode(finalPath,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite |
                    UnixFileMode.GroupRead | UnixFileMode.GroupWrite |
                    UnixFileMode.OtherRead | UnixFileMode.OtherWrite);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Couldn't set permissions on {Path}", finalPath);
            }
        }

        job.Update(status: DownloadStatus.Completed, progress: 100, fileName: Path.GetFileName(finalPath));
    }

    private IEnumerable<string> BuildArguments(DownloadJob job, string jobTempDir)
    {
        string[] common =
        [
            "--no-playlist",
            "--no-simulate", // --print would otherwise imply a dry run
            "--newline",
            "--progress",
            "--no-mtime", // file date = download date, so the newest downloads sort first
            "--windows-filenames", // the folder is browsed from windows over samba
            "-P", $"home:{_options.Dir}",
            "-P", $"temp:{jobTempDir}",
            "-o", "%(title).150B [%(id)s].%(ext)s",
            "--progress-template",
            $"download:{ProgressPrefix}%(progress.status)s %(progress.downloaded_bytes)s %(progress.total_bytes)s %(progress.total_bytes_estimate)s %(progress.speed)s %(progress.eta)s",
            "--print", $"before_dl:{TitlePrefix}%(title)s",
            "--print", $"after_move:{FilePrefix}%(filepath)s",
        ];

        string[] format = job.Format switch
        {
            DownloadFormat.Best => ["-S", "res,ext:mp4:m4a", "--merge-output-format", "mp4"],
            DownloadFormat.Video1080 => ["-S", "res:1080,ext:mp4:m4a", "--merge-output-format", "mp4"],
            DownloadFormat.Video720 => ["-S", "res:720,ext:mp4:m4a", "--merge-output-format", "mp4"],
            DownloadFormat.AudioMp3 => ["-f", "ba/b", "-x", "--audio-format", "mp3", "--audio-quality", "0"],
            _ => throw new ArgumentOutOfRangeException(nameof(job), job.Format, null),
        };

        // "--" ends option parsing, so a url can never be read as a yt-dlp option.
        return [.. common, .. format, "--", job.Url];
    }

    private static void HandleOutputLine(DownloadJob job, string line)
    {
        if (line.StartsWith(TitlePrefix))
        {
            job.Update(title: line[TitlePrefix.Length..].Trim());
            return;
        }

        if (!line.StartsWith(ProgressPrefix)) return;

        // status downloaded total total_estimate speed eta — numbers, or "NA" when unknown.
        var parts = line[ProgressPrefix.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 6) return;

        var downloaded = ParseNumber(parts[1]);
        var total = ParseNumber(parts[2]) ?? ParseNumber(parts[3]);
        var speed = ParseNumber(parts[4]);
        var eta = ParseNumber(parts[5]);

        // "finished" means the file is downloaded; ffmpeg merging/converting may follow.
        var finished = parts[0] == "finished";
        double? progress = finished ? 100 : downloaded is not null && total is > 0 ? Math.Min(100, downloaded.Value / total.Value * 100) : null;

        job.Update(
            status: finished ? DownloadStatus.Processing : DownloadStatus.Downloading,
            progress: progress,
            speed: speed is not null ? $"{FormatBytes(speed.Value)}/s" : "",
            eta: eta is not null ? TimeSpan.FromSeconds(Math.Round(eta.Value)).ToString(@"h\:mm\:ss") : "");
    }

    private ProcessStartInfo CreateStartInfo() => new()
    {
        FileName = _options.YtDlpPath,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true,
    };

    private static async Task ReadLinesAsync(StreamReader reader, Action<string> onLine)
    {
        while (await reader.ReadLineAsync() is { } line) onLine(line);
    }

    private static double? ParseNumber(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static string FormatBytes(double bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        var unit = 0;
        while (bytes >= 1024 && unit < units.Length - 1)
        {
            bytes /= 1024;
            unit++;
        }
        return $"{bytes.ToString("0.0", CultureInfo.InvariantCulture)} {units[unit]}";
    }

    private void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Couldn't kill yt-dlp");
        }
    }

    private void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Couldn't clean up {Path}", path);
        }
    }

    private void PruneFinishedJobs()
    {
        foreach (var job in _jobs.Values.Where(j => j.IsFinished).OrderByDescending(j => j.CreatedAt).Skip(MaxJobsKept))
        {
            _jobs.TryRemove(job.Id, out _);
        }
    }
}
