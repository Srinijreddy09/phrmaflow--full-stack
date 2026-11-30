namespace PharmaFlow.Api.Models;

public class Rating
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public short Score { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}
