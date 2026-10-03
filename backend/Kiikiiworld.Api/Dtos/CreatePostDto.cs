using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Kiikiiworld.Api.Dtos;

// The kinds of post that can be created through this endpoint.
[JsonConverter(typeof(JsonStringEnumConverter<CreatePostType>))]
public enum CreatePostType
{
    Quote,
    Story,
    Photo,
    Video,
    Audio
}

public class CreatePostDto
{
    [Required]
    [EnumDataType(typeof(CreatePostType))]
    public CreatePostType Type { get; set; }

    [Required]
    [MaxLength(200)]
    public required string Title { get; set; }

    // Optional — Photo posts are typically image-first with just a caption in Title.
    public string? Body { get; set; }

    // Optional backdate, shown on the post and used for ordering. Defaults to now.
    public DateTime? CreatedAt { get; set; }

    // Required for Video posts: a https://www.youtube-nocookie.com/embed/<id> url.
    [MaxLength(500)]
    public string? VideoUrl { get; set; }
}
