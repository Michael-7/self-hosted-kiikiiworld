using Kiikiiworld.Api.Data;
using Kiikiiworld.Api.Dtos;
using Kiikiiworld.Api.Models;
using Kiikiiworld.Api.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;

namespace Kiikiiworld.Api.Endpoints;

public static class MediaEndpoints
{
    private const long MaxImageBytes = 15_000_000;
    private const long MaxAudioBytes = 300_000_000; // ~2h at 320kbps

    public static void MapMediaEndpoints(this WebApplication app)
    {
        app.MapPost("/posts/{postId:int}/media", async (int postId, IFormFile file, KiikiiContext dbContext, MediaStorage storage) =>
        {
            var post = await dbContext.Posts.FindAsync(postId);
            if (post is null) return Results.NotFound();

            if (file.Length == 0) return Results.BadRequest("No file uploaded.");
            if (file.Length > MaxImageBytes) return Results.BadRequest("Image too large (max 15MB).");

            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer);
            buffer.Position = 0;

            Image image;
            try
            {
                image = await Image.LoadAsync(buffer);
            }
            catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException)
            {
                return Results.BadRequest("File isn't a readable image.");
            }

            using (image)
            {
                var (url, originalUrl) = await storage.SaveImageAsync(image, buffer);

                var media = new Media
                {
                    Type = MediaType.Image,
                    Title = post.Title ?? file.FileName,
                    Url = url,
                    OriginalUrl = originalUrl,
                    PostId = postId,
                };

                dbContext.Media.Add(media);
                await dbContext.SaveChangesAsync();

                return Results.Created($"/posts/{postId}", new MediaDto
                {
                    Id = media.Id,
                    Type = media.Type,
                    Url = media.Url,
                    OriginalUrl = media.OriginalUrl,
                });
            }
        })
        .RequireAuthorization()
        .DisableAntiforgery();

        // One mp3 per Audio post.
        app.MapPost("/posts/{postId:int}/audio", async (int postId, IFormFile file, KiikiiContext dbContext, MediaStorage storage) =>
        {
            var post = await dbContext.Posts
                .Include(p => p.Type)
                .Include(p => p.Media)
                .FirstOrDefaultAsync(p => p.Id == postId);
            if (post is null) return Results.NotFound();

            if (post.Type?.Name != "Audio") return Results.BadRequest("Audio can only be added to Audio posts.");
            if (post.Media.Count > 0) return Results.BadRequest("This post already has audio.");

            if (file.Length == 0) return Results.BadRequest("No file uploaded.");
            if (file.Length > MaxAudioBytes) return Results.BadRequest("Audio too large (max 300MB).");

            await using var stream = file.OpenReadStream();
            if (!Path.GetExtension(file.FileName).Equals(".mp3", StringComparison.OrdinalIgnoreCase) || !await LooksLikeMp3Async(stream))
            {
                return Results.BadRequest("File isn't an mp3.");
            }

            stream.Position = 0;
            var url = await storage.SaveAudioAsync(stream);

            var media = new Media
            {
                Type = MediaType.Audio,
                Title = post.Title ?? file.FileName,
                Url = url,
                PostId = postId,
            };

            dbContext.Media.Add(media);
            await dbContext.SaveChangesAsync();

            return Results.Created($"/posts/{postId}", new MediaDto
            {
                Id = media.Id,
                Type = media.Type,
                Url = media.Url,
            });
        })
        .RequireAuthorization()
        .DisableAntiforgery()
        // Kestrel caps request bodies at ~28MB and forms at 128MB by default; mp3s get bigger than that.
        .WithMetadata(new RequestSizeLimitAttribute(MaxAudioBytes + 1_000_000))
        .WithMetadata(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MaxAudioBytes + 1_000_000 });
    }

    // An mp3 starts with an ID3 tag or straight away with an MPEG audio frame sync (11 set bits).
    private static async Task<bool> LooksLikeMp3Async(Stream stream)
    {
        var header = new byte[3];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        if (read < header.Length) return false;

        var hasId3Tag = header[0] == 'I' && header[1] == 'D' && header[2] == '3';
        var hasFrameSync = header[0] == 0xFF && (header[1] & 0xE0) == 0xE0;
        return hasId3Tag || hasFrameSync;
    }
}
