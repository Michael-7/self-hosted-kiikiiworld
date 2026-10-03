using Kiikiiworld.Api.Downloads;
using Kiikiiworld.Api.Dtos;
using Kiikiiworld.Api.Options;
using Microsoft.Extensions.Options;

namespace Kiikiiworld.Api.Endpoints;

// Admin-only yt-dlp front end. Finished files land in DownloadOptions.Dir (the samba share).
public static class DownloadEndpoints
{
    public static void MapDownloadEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/downloads").RequireAuthorization();

        // Jobs + files in one call, so the admin page can poll a single endpoint.
        group.MapGet("/", (DownloadQueue queue, IOptions<DownloadOptions> options) =>
        {
            return Results.Ok(new DownloadsDto
            {
                Jobs = queue.Jobs.Select(j => j.ToDto()).ToList(),
                Files = ListFiles(options.Value.Dir),
            });
        });

        group.MapPost("/", (CreateDownloadDto dto, DownloadQueue queue) =>
        {
            var url = dto.Url.Trim();
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["url"] = ["Enter a valid http(s) url."] });
            }

            var job = queue.Enqueue(uri.AbsoluteUri, dto.Format);
            return Results.Accepted("/downloads", job.ToDto());
        });

        group.MapDelete("/jobs/{id:guid}", (Guid id, DownloadQueue queue) =>
        {
            return queue.CancelOrRemove(id) ? Results.NoContent() : Results.NotFound();
        });

        group.MapGet("/files/{name}", (string name, IOptions<DownloadOptions> options) =>
        {
            var path = ResolveFile(options.Value.Dir, name);
            if (path is null) return Results.NotFound();

            return Results.File(path, "application/octet-stream", fileDownloadName: name, enableRangeProcessing: true);
        });

        group.MapDelete("/files/{name}", (string name, IOptions<DownloadOptions> options) =>
        {
            var path = ResolveFile(options.Value.Dir, name);
            if (path is null) return Results.NotFound();

            File.Delete(path);
            return Results.NoContent();
        });

        group.MapPost("/update-ytdlp", async (DownloadQueue queue, CancellationToken cancellationToken) =>
        {
            var (success, output) = await queue.UpdateYtDlpAsync(cancellationToken);
            return success ? Results.Ok(new { output }) : Results.Problem(output);
        });
    }

    private static List<DownloadFileDto> ListFiles(string dir)
    {
        if (!Directory.Exists(dir)) return [];

        return new DirectoryInfo(dir)
            .EnumerateFiles()
            .Where(f => !f.Name.StartsWith('.'))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f => new DownloadFileDto { Name = f.Name, Size = f.Length, ModifiedAt = f.LastWriteTimeUtc })
            .ToList();
    }

    // Only plain file names directly inside the downloads folder — no paths, no traversal.
    private static string? ResolveFile(string dir, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name != Path.GetFileName(name) || name.StartsWith('.')) return null;

        var root = Path.GetFullPath(dir);
        var path = Path.GetFullPath(Path.Combine(root, name));
        if (Path.GetDirectoryName(path) != root.TrimEnd(Path.DirectorySeparatorChar)) return null;

        return File.Exists(path) ? path : null;
    }
}
