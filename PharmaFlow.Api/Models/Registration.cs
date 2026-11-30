namespace PharmaFlow.Api.Models;

public class Registration
{
    public Guid Id { get; set; }
    public Guid LaboratoryId { get; set; }
    public Guid SubmittedByUserId { get; set; }
    public string Status { get; set; } = "PENDING";
    public string? AdminRemark { get; set; }
    public short SubmissionAttempt { get; set; } = 1;
    public DateTime SubmittedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public Guid? DecidedByUserId { get; set; }
}
