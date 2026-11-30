namespace PharmaFlow.Api.Models;

public class Equipment
{
    public Guid Id { get; set; }
    public Guid LaboratoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "ACTIVE";
    public bool IsDraft { get; set; } = true;
    public int DraftStep { get; set; } = 1;
    public string? ImageStorageKey { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
