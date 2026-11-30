using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace PharmaFlow.Api.Contracts;

/// <summary>Credentials used to authenticate a PharmaFlow user.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}

/// <summary>Public profile fields for an authenticated user.</summary>
public sealed record UserResponse(
    Guid Id,
    Guid? LaboratoryId,
    string FullName,
    string Email,
    string Role,
    string Status,
    string? LaboratoryName);

/// <summary>Fields that an authenticated user may update on their profile.</summary>
public sealed record UpdateUserProfileRequest
{
    [Required, MaxLength(200)]
    public required string FullName { get; init; }
}

/// <summary>Credentials required to change an authenticated user's password.</summary>
public sealed record ChangePasswordRequest
{
    [Required]
    public required string CurrentPassword { get; init; }

    [Required, MinLength(8)]
    public required string NewPassword { get; init; }
}

/// <summary>A JWT and the authenticated user's public profile.</summary>
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserResponse User);

/// <summary>Starts a password reset for an email address.</summary>
public sealed record PasswordResetRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }
}

/// <summary>Indicates that a password reset request was accepted.</summary>
public sealed record PasswordResetResponse(bool Accepted, string? DevelopmentToken);

/// <summary>Completes a password reset using the one-time token.</summary>
public sealed record CompletePasswordResetRequest
{
    [Required]
    public required string Token { get; init; }

    [Required, MinLength(8)]
    public required string NewPassword { get; init; }
}

/// <summary>Registers a requester or provider laboratory with its licence document.</summary>
public sealed record RegisterLaboratoryRequest
{
    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [Required, RegularExpression("^(REQUESTER|PROVIDER)$")]
    public required string Type { get; init; }

    [Required, MaxLength(200)]
    public required string ContactName { get; init; }

    [Required, EmailAddress, MaxLength(320)]
    public required string Email { get; init; }

    [Required, MinLength(8)]
    public required string Password { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    [Required, MaxLength(500)]
    public required string StreetAddress { get; init; }

    [Required, MaxLength(120)]
    public required string City { get; init; }

    [Required, MaxLength(120)]
    public required string State { get; init; }

    [MaxLength(120)]
    public string Country { get; init; } = "India";

    [Required, MaxLength(20)]
    public required string PostalCode { get; init; }

    [MaxLength(8)]
    public string PhoneCountryCode { get; init; } = "+91";

    [Required, MaxLength(30)]
    public required string PhoneNumber { get; init; }

    [Required, MaxLength(100)]
    public required string LicenceNumber { get; init; }

    [Required, MaxLength(200)]
    public required string IssuingAuthority { get; init; }

    public DateOnly? LicenceIssuedOn { get; init; }
    public DateOnly? LicenceExpiresOn { get; init; }
    public string[]? WorkingDays { get; init; }
    public TimeOnly? OpeningTime { get; init; }
    public TimeOnly? ClosingTime { get; init; }

    [Required]
    public required IFormFile LicenceDocument { get; init; }
}

/// <summary>A submitted laboratory registration.</summary>
public sealed record RegistrationResponse(Guid Id, string Status, DateTimeOffset SubmittedAt);

/// <summary>The current review state of a laboratory registration.</summary>
public sealed record RegistrationStatusResponse(
    Guid Id,
    string LaboratoryName,
    string Status,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? DecidedAt,
    string? Remark,
    short SubmissionAttempt,
    IReadOnlyList<RegistrationHistoryResponse> History);

/// <summary>A decision or submission event in a registration's review history.</summary>
public sealed record RegistrationHistoryResponse(
    string Status,
    string? Remark,
    DateTimeOffset CreatedAt);

/// <summary>Metadata for a licence document attached to a registration.</summary>
public sealed record RegistrationDocumentResponse(
    Guid Id,
    string OriginalFilename,
    string ContentType,
    long FileSizeBytes,
    DateTimeOffset UploadedAt);

/// <summary>A pending registration for administrator review.</summary>
public sealed record PendingRegistrationResponse(
    Guid Id,
    string LaboratoryName,
    string Type,
    string Email,
    DateTimeOffset SubmittedAt);

/// <summary>Counts of records used for the administrator overview.</summary>
public sealed record AdminOverviewResponse(
    int PendingRegistrations,
    int Laboratories,
    int Users,
    int Bookings,
    int Reports,
    int ApprovedRequesters,
    int ApprovedProviders,
    int ActiveLaboratories,
    int InactiveLaboratories,
    int RejectedRegistrations);

/// <summary>Administrator view of a registered laboratory and its account.</summary>
public sealed record AdminLaboratoryResponse(
    Guid Id,
    Guid RegistrationId,
    Guid UserId,
    string Name,
    string Type,
    string Status,
    string ContactName,
    string Email,
    string PhoneCountryCode,
    string PhoneNumber,
    string City,
    string State,
    string Country,
    string PostalCode,
    string LicenceNumber,
    string IssuingAuthority,
    DateOnly? LicenceIssuedOn,
    DateOnly? LicenceExpiresOn,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt);


/// <summary>Administrator review details for a registration.</summary>
public sealed record AdminRegistrationResponse(
    Guid Id,
    Guid LaboratoryId,
    Guid UserId,
    string LaboratoryName,
    string Type,
    string Status,
    string ContactName,
    string Email,
    string PhoneCountryCode,
    string PhoneNumber,
    string StreetAddress,
    string City,
    string State,
    string Country,
    string PostalCode,
    string LicenceNumber,
    string IssuingAuthority,
    DateOnly? LicenceIssuedOn,
    DateOnly? LicenceExpiresOn,
    short SubmissionAttempt,
    string? Remark,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? DecidedAt);

/// <summary>Decision information for approving or rejecting a registration.</summary>
public sealed record RegistrationDecisionRequest
{
    [MaxLength(2000)]
    public string? Remark { get; init; }
}

/// <summary>Changes an approved laboratory account's active state.</summary>
public sealed record SetLaboratoryStatusRequest
{
    [Required, RegularExpression("^(ACTIVE|INACTIVE)$")]
    public required string Status { get; init; }

    [MaxLength(2000)]
    public string? Reason { get; init; }
}

/// <summary>A laboratory profile exposed by the API.</summary>
public sealed record LaboratoryResponse(
    Guid Id,
    string Name,
    string Type,
    string Status,
    string? Description,
    string StreetAddress,
    string City,
    string State,
    string Country,
    string PostalCode,
    string PhoneCountryCode,
    string PhoneNumber,
    string LicenceNumber,
    string IssuingAuthority,
    DateOnly? LicenceIssuedOn,
    DateOnly? LicenceExpiresOn,
    string[]? WorkingDays,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Fields that a laboratory may change in its profile.</summary>
public sealed record UpdateLaboratoryProfileRequest
{
    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    [Required, MaxLength(30)]
    public required string PhoneNumber { get; init; }

    public string[]? WorkingDays { get; init; }
    public TimeOnly? OpeningTime { get; init; }
    public TimeOnly? ClosingTime { get; init; }
}

/// <summary>Equipment visible to providers and public catalogue clients.</summary>
public sealed record EquipmentResponse(
    Guid Id,
    Guid LaboratoryId,
    string Name,
    string? Model,
    string Description,
    string Status,
    bool IsDraft,
    int DraftStep,
    string? ImageStorageKey,
    DateTimeOffset? PublishedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Fields required to create provider equipment.</summary>
public sealed record CreateEquipmentRequest
{
    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [MaxLength(200)]
    public string? Model { get; init; }

    [Required, MinLength(10), MaxLength(4000)]
    public required string Description { get; init; }

    public bool IsDraft { get; init; } = true;
    [Range(1, 4)]
    public int DraftStep { get; init; } = 1;
}

/// <summary>Fields that may be changed on provider equipment.</summary>
public sealed record UpdateEquipmentRequest
{
    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [MaxLength(200)]
    public string? Model { get; init; }

    [Required, MinLength(10), MaxLength(4000)]
    public required string Description { get; init; }

    [Required, RegularExpression("^(ACTIVE|INACTIVE)$")]
    public required string Status { get; init; }

    public bool IsDraft { get; init; }
    [Range(1, 4)]
    public int DraftStep { get; init; } = 1;
}

/// <summary>A laboratory testing service.</summary>
public sealed record ServiceResponse(
    Guid Id,
    Guid EquipmentId,
    string Name,
    string Description,
    decimal Price,
    string Currency,
    decimal MinimumSampleQuantity,
    string SampleUnit,
    string SampleType,
    string EstimatedDuration,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Fields required to create a laboratory testing service.</summary>
public sealed record CreateServiceRequest
{
    [Required]
    public required Guid EquipmentId { get; init; }

    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [Required, MaxLength(4000)]
    public required string Description { get; init; }

    [Range(0, double.MaxValue)]
    public required decimal Price { get; init; }

    [MaxLength(8)]
    public string Currency { get; init; } = "INR";

    [Range(double.Epsilon, double.MaxValue)]
    public required decimal MinimumSampleQuantity { get; init; }

    [Required, MaxLength(100)]
    public required string SampleUnit { get; init; }

    [Required, MaxLength(200)]
    public required string SampleType { get; init; }

    [Required, MaxLength(100)]
    public required string EstimatedDuration { get; init; }
}

/// <summary>Fields that may be changed on a laboratory testing service.</summary>
public sealed record UpdateServiceRequest
{
    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [Required, MaxLength(4000)]
    public required string Description { get; init; }

    [Range(0, double.MaxValue)]
    public required decimal Price { get; init; }

    [MaxLength(8)]
    public string Currency { get; init; } = "INR";

    [Range(double.Epsilon, double.MaxValue)]
    public required decimal MinimumSampleQuantity { get; init; }

    [Required, MaxLength(100)]
    public required string SampleUnit { get; init; }

    [Required, MaxLength(200)]
    public required string SampleType { get; init; }

    [Required, MaxLength(100)]
    public required string EstimatedDuration { get; init; }

    [Required, RegularExpression("^(ACTIVE|INACTIVE)$")]
    public required string Status { get; init; }
}

/// <summary>An available or held appointment slot.</summary>
public sealed record AvailabilitySlotResponse(
    Guid Id,
    Guid ServiceId,
    DateOnly AvailableOn,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Fields required to create an appointment slot.</summary>
public sealed record CreateAvailabilitySlotRequest
{
    [Required]
    public required Guid ServiceId { get; init; }

    public required DateOnly AvailableOn { get; init; }
    public required TimeOnly StartsAt { get; init; }
    public required TimeOnly EndsAt { get; init; }
}

/// <summary>Fields that may be changed on an appointment slot.</summary>
public sealed record UpdateAvailabilitySlotRequest
{
    public required DateOnly AvailableOn { get; init; }
    public required TimeOnly StartsAt { get; init; }
    public required TimeOnly EndsAt { get; init; }

    [Required, RegularExpression("^(AVAILABLE|HELD|UNAVAILABLE)$")]
    public required string Status { get; init; }
}

/// <summary>A booking and its related catalogue labels.</summary>
public sealed record BookingResponse(
    Guid Id,
    Guid RequesterLaboratoryId,
    Guid ProviderLaboratoryId,
    Guid ServiceId,
    Guid AvailabilitySlotId,
    DateOnly AvailableOn,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    string RequesterLaboratoryName,
    string ProviderLaboratoryName,
    string EquipmentName,
    string ServiceName,
    decimal AgreedPrice,
    string Currency,
    string Status,
    string PaymentStatus,
    string? DecisionReason,
    DateTimeOffset RequestedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CancelledAt);

/// <summary>Creates a booking for an available service slot.</summary>
public sealed record CreateBookingRequest
{
    [Required]
    public required Guid ServiceId { get; init; }

    [Required]
    public required Guid AvailabilitySlotId { get; init; }
}

/// <summary>A provider's reason for rejecting a booking.</summary>
public sealed record RejectBookingRequest
{
    [Required, MinLength(10), MaxLength(2000)]
    public required string Reason { get; init; }
}

/// <summary>Sample details submitted for a confirmed booking.</summary>
public sealed record SubmitSampleRequest
{
    [Required, MaxLength(200)]
    public required string SampleName { get; init; }

    [Required, MaxLength(200)]
    public required string SampleType { get; init; }

    [Range(double.Epsilon, double.MaxValue)]
    public required decimal Quantity { get; init; }

    [Required, MaxLength(100)]
    public required string Unit { get; init; }

    [MaxLength(2000)]
    public string? HandlingInstructions { get; init; }
}

/// <summary>Sample details attached to a booking.</summary>
public sealed record BookingSampleResponse(
    Guid Id,
    Guid BookingId,
    string SampleName,
    string SampleType,
    decimal Quantity,
    string Unit,
    string? HandlingInstructions);

/// <summary>A status-history entry for a booking.</summary>
public sealed record BookingStatusHistoryResponse(
    Guid Id,
    string Status,
    string? Note,
    DateTimeOffset CreatedAt);

/// <summary>A laboratory report and its stored-file metadata.</summary>
public sealed record ReportResponse(
    Guid Id,
    Guid BookingId,
    string Title,
    string? Description,
    string OriginalFilename,
    string ContentType,
    long FileSizeBytes,
    DateTimeOffset UploadedAt);

/// <summary>Uploads a final report for a completed test.</summary>
public sealed record CreateReportRequest
{
    [Required]
    public required Guid BookingId { get; init; }

    [Required, MaxLength(200)]
    public required string Title { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    [Required]
    public required IFormFile File { get; init; }
}

/// <summary>A rating and feedback entry.</summary>
public sealed record RatingResponse(
    Guid Id,
    Guid BookingId,
    Guid RequesterLaboratoryId,
    Guid ProviderLaboratoryId,
    Guid ServiceId,
    string RequesterLaboratoryName,
    string ProviderLaboratoryName,
    string ServiceName,
    short Score,
    string? Comment,
    DateTimeOffset CreatedAt);

/// <summary>Submits a rating for a completed booking.</summary>
public sealed record CreateRatingRequest
{
    [Required]
    public required Guid BookingId { get; init; }

    [Range(1, 5)]
    public required short Score { get; init; }

    [MaxLength(2000)]
    public string? Comment { get; init; }
}

/// <summary>Starts a simulated payment for a requester-owned booking.</summary>
public sealed record CreatePaymentRequest
{
    [Required]
    public required Guid BookingId { get; init; }

    [Required, RegularExpression("^(UPI|Card|NetBanking)$")]
    public required string PaymentMethod { get; init; }
}

/// <summary>A recorded payment receipt.</summary>
public sealed record PaymentResponse(
    Guid Id,
    Guid BookingId,
    decimal Amount,
    string Currency,
    string PaymentMethod,
    string TransactionReference,
    string Status,
    DateTimeOffset? PaidAt,
    DateTimeOffset CreatedAt);

/// <summary>Booking and price details shown before payment.</summary>
public sealed record BookingPaymentSummaryResponse(
    Guid BookingId,
    string BookingStatus,
    string PaymentStatus,
    string ServiceName,
    string EquipmentName,
    string LaboratoryName,
    string LaboratoryAddress,
    decimal ServiceAmount,
    decimal PlatformFee,
    decimal TotalAmount,
    string Currency,
    PaymentResponse? Payment);
