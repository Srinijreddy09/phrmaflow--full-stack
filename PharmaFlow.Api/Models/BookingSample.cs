namespace PharmaFlow.Api.Models;

public class BookingSample
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public string SampleName { get; set; } = string.Empty;
    public string SampleType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string? HandlingInstructions { get; set; }
}
