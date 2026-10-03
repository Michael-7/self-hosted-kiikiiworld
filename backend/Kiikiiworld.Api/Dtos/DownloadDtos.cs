using System.ComponentModel.DataAnnotations;
using Kiikiiworld.Api.Downloads;

namespace Kiikiiworld.Api.Dtos;

public class CreateDownloadDto
{
    [Required]
    [MaxLength(2000)]
    public required string Url { get; set; }

    [Required]
    [EnumDataType(typeof(DownloadFormat))]
    public DownloadFormat Format { get; set; }
}

public class DownloadJobDto
{
    public Guid Id { get; set; }
    public required string Url { get; set; }

    public DownloadFormat Format { get; set; }
    public DownloadStatus Status { get; set; }

    public double? Progress { get; set; }
    public string? Speed { get; set; }
    public string? Eta { get; set; }
    public string? Title { get; set; }
    public string? FileName { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DownloadFileDto
{
    public required string Name { get; set; }
    public long Size { get; set; }
    public DateTime ModifiedAt { get; set; }
}

public class DownloadsDto
{
    public required List<DownloadJobDto> Jobs { get; set; }
    public required List<DownloadFileDto> Files { get; set; }
}
