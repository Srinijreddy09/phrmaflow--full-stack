using Microsoft.AspNetCore.Http;
using PharmaFlow.Api.Contracts;

namespace PharmaFlow.Api.Services;

public sealed record JwtSigningConfiguration(string SigningKey, string Issuer, string Audience);

public sealed record StoredUpload(
    string Key,
    string OriginalFilename,
    string ContentType,
    long FileSizeBytes);

public sealed record StoredDocument(
    string StorageKey,
    string OriginalFilename,
    string ContentType);

public interface IJwtTokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(PharmaFlow.Api.Models.User user);
}

public interface IUploadStorage
{
    Task<StoredUpload> StoreAsync(IFormFile file, CancellationToken cancellationToken);
    FileStream OpenRead(string key);
    void Delete(string key);
}

public interface IAuthApiService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<UserResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<UserResponse?> UpdateCurrentUserAsync(Guid userId, UpdateUserProfileRequest request, CancellationToken cancellationToken);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);
    Task<PasswordResetResponse> RequestPasswordResetAsync(string email, bool isDevelopment, CancellationToken cancellationToken);
    Task<bool> CompletePasswordResetAsync(CompletePasswordResetRequest request, CancellationToken cancellationToken);
}

public interface IRegistrationApiService
{
    Task<RegistrationResponse> RegisterAsync(RegisterLaboratoryRequest request, CancellationToken cancellationToken);
    Task<RegistrationStatusResponse?> GetStatusAsync(Guid registrationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistrationDocumentResponse>> GetDocumentsAsync(Guid registrationId, CancellationToken cancellationToken);
    Task<StoredDocument?> GetDocumentAsync(Guid documentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistrationDocumentResponse>> GetMyDocumentsAsync(Guid laboratoryId, CancellationToken cancellationToken);
    Task<StoredDocument?> GetMyDocumentAsync(Guid laboratoryId, Guid documentId, CancellationToken cancellationToken);
}

public interface IAdminApiService
{
    Task<IReadOnlyList<PendingRegistrationResponse>> GetPendingRegistrationsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminRegistrationResponse>> GetRegistrationsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminLaboratoryResponse>> GetLaboratoriesAsync(CancellationToken cancellationToken);
    Task<AdminLaboratoryResponse?> GetLaboratoryAsync(Guid laboratoryId, CancellationToken cancellationToken);
    Task<AdminRegistrationResponse?> GetRegistrationAsync(Guid registrationId, CancellationToken cancellationToken);
    Task SetLaboratoryStatusAsync(Guid laboratoryId, Guid adminId, string status, string? reason, CancellationToken cancellationToken);
    Task DecideRegistrationAsync(Guid registrationId, Guid adminId, bool approve, string? remark, CancellationToken cancellationToken);
    Task<AdminOverviewResponse> GetOverviewAsync(CancellationToken cancellationToken);
}

public interface ICatalogApiService
{
    Task<IReadOnlyList<LaboratoryResponse>> GetLaboratoriesAsync(string? search, CancellationToken cancellationToken);
    Task<LaboratoryResponse?> GetLaboratoryAsync(Guid laboratoryId, CancellationToken cancellationToken);
    Task<LaboratoryResponse> UpdateMyLaboratoryAsync(Guid laboratoryId, UpdateLaboratoryProfileRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<EquipmentResponse>> GetEquipmentsAsync(Guid? laboratoryId, bool publicOnly, CancellationToken cancellationToken);
    Task<EquipmentResponse?> GetEquipmentAsync(Guid equipmentId, CancellationToken cancellationToken);
    Task<StoredDocument?> GetEquipmentImageAsync(Guid equipmentId, Guid? ownerLaboratoryId, CancellationToken cancellationToken);
    Task<EquipmentResponse> UpdateEquipmentImageAsync(Guid laboratoryId, Guid equipmentId, IFormFile file, CancellationToken cancellationToken);
    Task<EquipmentResponse> CreateEquipmentAsync(Guid laboratoryId, CreateEquipmentRequest request, CancellationToken cancellationToken);
    Task<EquipmentResponse?> UpdateEquipmentAsync(Guid laboratoryId, Guid equipmentId, UpdateEquipmentRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteEquipmentAsync(Guid laboratoryId, Guid equipmentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceResponse>> GetServicesAsync(Guid? laboratoryId, CancellationToken cancellationToken);
    Task<ServiceResponse?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken);
    Task<ServiceResponse> CreateServiceAsync(Guid laboratoryId, CreateServiceRequest request, CancellationToken cancellationToken);
    Task<ServiceResponse?> UpdateServiceAsync(Guid laboratoryId, Guid serviceId, UpdateServiceRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteServiceAsync(Guid laboratoryId, Guid serviceId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AvailabilitySlotResponse>> GetAvailabilityAsync(Guid? serviceId, Guid? laboratoryId, bool availableOnly, CancellationToken cancellationToken);
    Task<AvailabilitySlotResponse> CreateAvailabilityAsync(Guid laboratoryId, CreateAvailabilitySlotRequest request, CancellationToken cancellationToken);
    Task<AvailabilitySlotResponse?> UpdateAvailabilityAsync(Guid laboratoryId, Guid slotId, UpdateAvailabilitySlotRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAvailabilityAsync(Guid laboratoryId, Guid slotId, CancellationToken cancellationToken);
}

public interface IBookingApiService
{
    Task<BookingResponse> CreateBookingAsync(Guid requesterLaboratoryId, Guid requesterUserId, CreateBookingRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingResponse>> GetRequesterBookingsAsync(Guid requesterLaboratoryId, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingResponse>> GetProviderBookingsAsync(Guid providerLaboratoryId, CancellationToken cancellationToken);
    Task<BookingResponse?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken);
    Task ApproveBookingAsync(Guid providerLaboratoryId, Guid userId, Guid bookingId, CancellationToken cancellationToken);
    Task RejectBookingAsync(Guid providerLaboratoryId, Guid userId, Guid bookingId, string reason, CancellationToken cancellationToken);
    Task CancelBookingAsync(Guid requesterLaboratoryId, Guid userId, Guid bookingId, CancellationToken cancellationToken);
    Task<BookingSampleResponse?> GetSampleAsync(Guid laboratoryId, bool provider, Guid bookingId, CancellationToken cancellationToken);
    Task SubmitSampleAsync(Guid requesterLaboratoryId, Guid userId, Guid bookingId, SubmitSampleRequest request, CancellationToken cancellationToken);
    Task MarkSampleDispatchedAsync(Guid requesterLaboratoryId, Guid userId, Guid bookingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingStatusHistoryResponse>> GetHistoryAsync(Guid laboratoryId, bool provider, Guid bookingId, CancellationToken cancellationToken);
    Task MoveTestingToNextStageAsync(Guid providerLaboratoryId, Guid userId, Guid bookingId, CancellationToken cancellationToken);
}

public interface IReportApiService
{
    Task<IReadOnlyList<ReportResponse>> GetRequesterReportsAsync(Guid laboratoryId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReportResponse>> GetProviderReportsAsync(Guid laboratoryId, CancellationToken cancellationToken);
    Task<ReportResponse?> GetReportAsync(Guid reportId, Guid laboratoryId, bool provider, CancellationToken cancellationToken);
    Task<ReportResponse> UploadReportAsync(Guid providerLaboratoryId, Guid userId, CreateReportRequest request, CancellationToken cancellationToken);
    Task<StoredDocument?> GetReportFileAsync(Guid reportId, Guid laboratoryId, bool provider, CancellationToken cancellationToken);
}

public interface IRatingApiService
{
    Task<IReadOnlyList<RatingResponse>> GetRatingsAsync(
        Guid? laboratoryId,
        Guid? serviceId,
        CancellationToken cancellationToken);
    Task<RatingResponse?> GetRatingAsync(Guid ratingId, CancellationToken cancellationToken);
    Task<RatingResponse> CreateRatingAsync(Guid requesterLaboratoryId, CreateRatingRequest request, CancellationToken cancellationToken);
}

public interface IPaymentApiService
{
    Task<BookingPaymentSummaryResponse?> GetBookingSummaryAsync(
        Guid requesterLaboratoryId,
        Guid bookingId,
        CancellationToken cancellationToken);
    Task<PaymentResponse> ProcessPaymentAsync(
        Guid requesterLaboratoryId,
        Guid requesterUserId,
        CreatePaymentRequest request,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentResponse>> GetRequesterPaymentsAsync(
        Guid requesterLaboratoryId,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentResponse>> GetLaboratoryPaymentsAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken);
}
