namespace PharmaFlow.Api.Models;

public class Laboratory
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = "ACTIVE";
    public string? Description { get; set; }
    public string StreetAddress { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Country { get; set; } = "India";
    public string PostalCode { get; set; } = string.Empty;
    public string PhoneCountryCode { get; set; } = "+91";
    public string PhoneNumber { get; set; } = string.Empty;
    public string LicenceNumber { get; set; } = string.Empty;
    public string IssuingAuthority { get; set; } = string.Empty;
    public DateOnly? LicenceIssuedOn { get; set; }
    public DateOnly? LicenceExpiresOn { get; set; }
    public string[]? WorkingDays { get; set; }
    public TimeOnly? OpeningTime { get; set; }
    public TimeOnly? ClosingTime { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
