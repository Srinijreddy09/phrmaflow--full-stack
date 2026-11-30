namespace PharmaFlow.Api.Models;

public class RegistrationStatusHistory
{
    public Guid Id { get; set; }
    public Guid RegistrationId { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; }
}
