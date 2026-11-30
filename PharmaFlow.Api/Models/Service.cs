namespace PharmaFlow.Api.Models;

public class Service
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "INR";
    public decimal MinimumSampleQuantity { get; set; }
    public string SampleUnit { get; set; } = string.Empty;
    public string SampleType { get; set; } = string.Empty;
    public string EstimatedDuration { get; set; } = string.Empty;
    public string Status { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}