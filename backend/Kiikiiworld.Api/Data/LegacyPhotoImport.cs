using Kiikiiworld.Api.Models;
using Kiikiiworld.Api.Storage;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;

namespace Kiikiiworld.Api.Data;

public static class LegacyPhotoImport
{
    private const string LegacyS3Prefix = "https://kiikiiworld-serverless-prd-image.s3.eu-central-1.amazonaws.com/";

    // The seed migration links photo posts to the old S3 bucket. Swap each of those for a local copy
    // from the import folder (same filename as on S3), processed like a regular upload.
    // Rows already pointing at local files are left alone, so this is safe to run on every startup.
    public static async Task ImportLegacyPhotosAsync(this WebApplication app, string importDir)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<KiikiiContext>();
        var storage = scope.ServiceProvider.GetRequiredService<MediaStorage>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<KiikiiContext>>();

        var legacyMedia = await dbContext.Media
            .Where(m => m.Type == MediaType.Image && m.Url.StartsWith(LegacyS3Prefix))
            .ToListAsync();
        if (legacyMedia.Count == 0) return;

        if (!Directory.Exists(importDir))
        {
            logger.LogWarning("{Count} photos still point at S3, but import folder {Dir} doesn't exist.",
                legacyMedia.Count, importDir);
            return;
        }

        var imported = 0;
        foreach (var media in legacyMedia)
        {
            var fileName = Uri.UnescapeDataString(media.Url[LegacyS3Prefix.Length..]);
            var path = Path.Combine(importDir, fileName);
            if (!File.Exists(path))
            {
                logger.LogWarning("No local file for legacy photo {FileName}, keeping the S3 url.", fileName);
                continue;
            }

            await using var source = File.OpenRead(path);
            using var image = await Image.LoadAsync(source);
            (media.Url, media.OriginalUrl) = await storage.SaveImageAsync(image, source);

            // Save per photo so a crash halfway doesn't leave files on disk with no row pointing at them.
            await dbContext.SaveChangesAsync();
            imported++;
        }

        logger.LogInformation("Imported {Imported}/{Total} legacy photos from {Dir}.", imported, legacyMedia.Count, importDir);
    }
}
