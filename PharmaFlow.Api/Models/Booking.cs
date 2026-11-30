namespace PharmaFlow.Api.Models;

public class Booking
{
    public Guid Id { get; set; }
    public Guid RequesterLaboratoryId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid AvailabilitySlotId { get; set; }
    public decimal AgreedPrice { get; set; }
    public string Currency { get; set; } = "INR";
    public string PaymentStatus { get; set; } = "Unpaid";
    public string Status { get; set; } = "PENDING_PROVIDER_APPROVAL";
    public string? DecisionReason { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}
