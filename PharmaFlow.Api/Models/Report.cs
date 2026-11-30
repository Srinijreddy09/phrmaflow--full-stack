namespace PharmaFlow.Api.Models;

public class Report
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string OriginalFilename { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}