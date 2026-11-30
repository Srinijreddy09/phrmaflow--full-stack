namespace PharmaFlow.Api.Models;

public class AvailabilitySlot
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public DateOnly AvailableOn { get; set; }
    public TimeOnly StartsAt { get; set; }
    public TimeOnly EndsAt { get; set; }
    public string Status { get; set; } = "AVAILABLE";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
