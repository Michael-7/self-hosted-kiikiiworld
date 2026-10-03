using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Kiikiiworld.Api.Storage;

public class MediaStorage
{
    public string DataDir { get; }
    public string ImageOriginalDir { get; }
    public string ImageOptimizedDir { get; }
    public string AudioDir { get; }

    public MediaStorage(string dataDir)
    {
        DataDir = Path.GetFullPath(dataDir);
        ImageOriginalDir = Path.Combine(DataDir, "media", "images", "original");
        ImageOptimizedDir = Path.Combine(DataDir, "media", "images", "optimized");
        AudioDir = Path.Combine(DataDir, "media", "audio");

        Directory.CreateDirectory(ImageOriginalDir);
        Directory.CreateDirectory(ImageOptimizedDir);
        Directory.CreateDirectory(AudioDir);
    }

    // Stored as-is; served by the /media static files middleware, which handles range requests for seeking.
    public async Task<string> SaveAudioAsync(Stream source)
    {
        var fileName = $"{Guid.NewGuid():N}.mp3";
        await using (var fs = File.Create(Path.Combine(AudioDir, fileName)))
            await source.CopyToAsync(fs);

        return $"/media/audio/{fileName}";
    }

    // Stores the untouched original next to a 640px-wide webp for display.
    // Expects `source` to hold the bytes `image` was decoded from, and mutates `image`.
    public async Task<(string Url, string OriginalUrl)> SaveImageAsync(Image image, Stream source)
    {
        var id = Guid.NewGuid().ToString("N");
        var ext = image.Metadata.DecodedImageFormat?.FileExtensions.FirstOrDefault() ?? "img";

        source.Position = 0;
        var originalFileName = $"{id}.{ext}";
        await using (var fs = File.Create(Path.Combine(ImageOriginalDir, originalFileName)))
            await source.CopyToAsync(fs);

        image.Mutate(x => x.Resize(new ResizeOptions
        {
            Size = new Size(640, 0),
            Mode = ResizeMode.Max,
        }));

        var optimizedFileName = $"{id}.webp";
        await image.SaveAsWebpAsync(
            Path.Combine(ImageOptimizedDir, optimizedFileName),
            new WebpEncoder { FileFormat = WebpFileFormatType.Lossy, Quality = 80 });

        return ($"/media/images/optimized/{optimizedFileName}", $"/media/images/original/{originalFileName}");
    }

    // Legacy Media rows (seeded from the old S3-backed site) point Url/OriginalUrl at
    // external URLs, not local files — skip anything that isn't one of ours.
    public void TryDeleteByUrl(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/media/")) return;

        var path = Path.Combine(DataDir, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (!Path.GetFullPath(path).StartsWith(DataDir)) return;

        if (File.Exists(path)) File.Delete(path);
    }
}
