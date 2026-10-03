namespace Kiikiiworld.Api.Options;

public class DownloadOptions
{
    // Where finished downloads end up. In docker this is the samba share mounted at /downloads.
    public string Dir { get; set; } = "";

    // Partial downloads live here until yt-dlp is done, so the share only ever shows finished files.
    public string TempDir { get; set; } = "";

    // Path or name (looked up on PATH) of the yt-dlp executable.
    public string YtDlpPath { get; set; } = "yt-dlp";

    // Run `yt-dlp -U` on startup. YouTube breaks old versions regularly.
    public bool AutoUpdate { get; set; }
}
