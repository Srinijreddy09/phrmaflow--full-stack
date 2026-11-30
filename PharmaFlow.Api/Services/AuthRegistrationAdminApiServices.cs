using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Data;
using PharmaFlow.Api.Helpers;
using PharmaFlow.Api.Models;
using PharmaFlow.Api.DomainServices;

namespace PharmaFlow.Api.Services;

internal static class ApiDateTime
{
    public static DateTimeOffset ToOffset(DateTime value)
        => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public static DateTimeOffset? ToOffset(DateTime? value)
        => value.HasValue ? ToOffset(value.Value) : null;
}

public sealed class AuthApiService(
    AppDbContext db,
    AuthService authService,
    IJwtTokenService tokenService) : IAuthApiService
{
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = await authService.LoginAsync(request.Email.Trim(), request.Password);
        if (!result.Success || result.User is null)
            return null;

        var (token, expiresAt) = tokenService.CreateToken(result.User);
        var user = await GetCurrentUserAsync(result.User.Id, cancellationToken);
        return user is null ? null : new LoginResponse(token, expiresAt, user);
    }

    public async Task<UserResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
        => await (
            from user in db.Users.AsNoTracking()
            join laboratory in db.Laboratories.AsNoTracking()
                on user.LaboratoryId equals laboratory.Id into laboratories
            from laboratory in laboratories.DefaultIfEmpty()
            where user.Id == userId
            select new UserResponse(
                user.Id,
                user.LaboratoryId,
                user.FullName,
                user.Email,
                user.Role,
                user.Status,
                laboratory == null ? null : laboratory.Name))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<UserResponse?> UpdateCurrentUserAsync(
        Guid userId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null)
            return null;

        user.FullName = request.FullName.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetCurrentUserAsync(userId, cancellationToken);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!ConsoleInputHelper.ValidPassword(request.NewPassword))
            throw new ArgumentException("Password must contain at least 8 characters, uppercase, lowercase, a number, and a special character.");

        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");
        if (!AuthService.VerifyPassword(request.CurrentPassword, user.PasswordHash))
            throw new ArgumentException("Current password is incorrect.");

        user.PasswordHash = AuthService.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PasswordResetResponse> RequestPasswordResetAsync(
        string email,
        bool isDevelopment,
        CancellationToken cancellationToken)
    {
        if (!isDevelopment)
            throw new EmailDeliveryUnavailableException();

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(
            item => item.Email.ToLower() == normalizedEmail,
            cancellationToken);
        if (user is null)
            return new PasswordResetResponse(true, null);

        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        return new PasswordResetResponse(true, token);
    }

    public async Task<bool> CompletePasswordResetAsync(
        CompletePasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        if (!ConsoleInputHelper.ValidPassword(request.NewPassword))
            throw new ArgumentException("Password must contain at least 8 characters, uppercase, lowercase, a number, and a special character.");

        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var resetToken = await db.PasswordResetTokens
            .FromSqlInterpolated($"""
                SELECT * FROM dev.password_reset_tokens
                WHERE token_hash = {tokenHash}
                  AND used_at IS NULL
                  AND expires_at > {now}
                FOR UPDATE
                """)
            .SingleOrDefaultAsync(cancellationToken);

        if (resetToken is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var user = await db.Users.SingleOrDefaultAsync(
            item => item.Id == resetToken.UserId,
            cancellationToken);
        if (user is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        user.PasswordHash = AuthService.HashPassword(request.NewPassword);
        resetToken.UsedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}

public sealed class RegistrationApiService(
    AppDbContext db,
    LaboratoryRegistrationService registrationService,
    IUploadStorage uploadStorage) : IRegistrationApiService
{
    public async Task<RegistrationResponse> RegisterAsync(
        RegisterLaboratoryRequest request,
        CancellationToken cancellationToken)
    {
        if (request.LicenceExpiresOn.HasValue &&
            request.LicenceIssuedOn.HasValue &&
            request.LicenceExpiresOn <= request.LicenceIssuedOn)
        {
            throw new ArgumentException("Licence expiry must be later than the issue date.");
        }

        if (request.OpeningTime.HasValue &&
            request.ClosingTime.HasValue &&
            request.ClosingTime <= request.OpeningTime)
        {
            throw new ArgumentException("Laboratory closing time must be later than opening time.");
        }

        var upload = await uploadStorage.StoreAsync(request.LicenceDocument, cancellationToken);
        var registered = false;
        try
        {
            var laboratory = new Laboratory
            {
                Name = request.Name.Trim(),
                Type = request.Type,
                Status = "ACTIVE",
                Description = request.Description,
                StreetAddress = request.StreetAddress,
                City = request.City,
                State = request.State,
                Country = request.Country,
                PostalCode = request.PostalCode,
                PhoneCountryCode = request.PhoneCountryCode,
                PhoneNumber = request.PhoneNumber,
                LicenceNumber = request.LicenceNumber,
                IssuingAuthority = request.IssuingAuthority,
                LicenceIssuedOn = request.LicenceIssuedOn,
                LicenceExpiresOn = request.LicenceExpiresOn,
                WorkingDays = request.WorkingDays,
                OpeningTime = request.OpeningTime,
                ClosingTime = request.ClosingTime
            };
            var user = new User
            {
                FullName = request.ContactName.Trim(),
                Email = request.Email.Trim().ToLowerInvariant(),
                PasswordHash = AuthService.HashPassword(request.Password)
            };

            var registrationId = await registrationService.RegisterAsync(
                laboratory,
                user,
                upload.Key,
                upload.OriginalFilename,
                upload.ContentType,
                upload.FileSizeBytes);
            registered = true;

            var submittedAt = await db.Registrations.AsNoTracking()
                .Where(registration => registration.Id == registrationId)
                .Select(registration => registration.SubmittedAt)
                .SingleAsync(cancellationToken);
            return new RegistrationResponse(
                registrationId,
                "PENDING",
                ApiDateTime.ToOffset(submittedAt));
        }
        finally
        {
            if (!registered)
                uploadStorage.Delete(upload.Key);
        }
    }

    public async Task<RegistrationStatusResponse?> GetStatusAsync(
        Guid registrationId,
        CancellationToken cancellationToken)
    {
        var registration = await db.Registrations.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == registrationId, cancellationToken);
        if (registration is null)
            return null;

        var laboratoryName = await db.Laboratories.AsNoTracking()
            .Where(item => item.Id == registration.LaboratoryId)
            .Select(item => item.Name)
            .SingleAsync(cancellationToken);
        var history = await db.RegistrationStatusHistory.AsNoTracking()
            .Where(item => item.RegistrationId == registrationId)
            .OrderBy(item => item.CreatedAt)
            .Select(item => new RegistrationHistoryResponse(
                item.Status,
                item.Remark,
                ApiDateTime.ToOffset(item.CreatedAt)))
            .ToListAsync(cancellationToken);
        return new RegistrationStatusResponse(
            registrationId,
            laboratoryName,
            registration.Status,
            ApiDateTime.ToOffset(registration.SubmittedAt),
            ApiDateTime.ToOffset(registration.DecidedAt),
            registration.AdminRemark,
            registration.SubmissionAttempt,
            history);
    }

    public async Task<IReadOnlyList<RegistrationDocumentResponse>> GetDocumentsAsync(
        Guid registrationId,
        CancellationToken cancellationToken)
        => await db.RegistrationDocuments.AsNoTracking()
            .Where(document => document.RegistrationId == registrationId)
            .OrderByDescending(document => document.UploadedAt)
            .Select(document => new RegistrationDocumentResponse(
                document.Id,
                document.OriginalFilename,
                document.ContentType,
                document.FileSizeBytes,
                ApiDateTime.ToOffset(document.UploadedAt)))
            .ToListAsync(cancellationToken);

    public async Task<StoredDocument?> GetDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken)
        => await db.RegistrationDocuments.AsNoTracking()
            .Where(document => document.Id == documentId)
            .Select(document => new StoredDocument(
                document.StorageKey,
                document.OriginalFilename,
                document.ContentType))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<RegistrationDocumentResponse>> GetMyDocumentsAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken)
        => await (
            from document in db.RegistrationDocuments.AsNoTracking()
            join registration in db.Registrations.AsNoTracking()
                on document.RegistrationId equals registration.Id
            where registration.LaboratoryId == laboratoryId
            orderby document.UploadedAt descending
            select new RegistrationDocumentResponse(
                document.Id,
                document.OriginalFilename,
                document.ContentType,
                document.FileSizeBytes,
                ApiDateTime.ToOffset(document.UploadedAt)))
            .ToListAsync(cancellationToken);

    public async Task<StoredDocument?> GetMyDocumentAsync(
        Guid laboratoryId,
        Guid documentId,
        CancellationToken cancellationToken)
        => await (
            from document in db.RegistrationDocuments.AsNoTracking()
            join registration in db.Registrations.AsNoTracking()
                on document.RegistrationId equals registration.Id
            where document.Id == documentId && registration.LaboratoryId == laboratoryId
            select new StoredDocument(
                document.StorageKey,
                document.OriginalFilename,
                document.ContentType))
            .SingleOrDefaultAsync(cancellationToken);
}

public sealed class AdminApiService(
    AppDbContext db,
    AdminVerificationService verificationService) : IAdminApiService
{
    public async Task<IReadOnlyList<PendingRegistrationResponse>> GetPendingRegistrationsAsync(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var registrations = await verificationService.PendingAsync();
        return registrations.Select(registration => new PendingRegistrationResponse(
            registration.Id,
            registration.Lab,
            registration.Type,
            registration.Email,
            ApiDateTime.ToOffset(registration.SubmittedAt))).ToArray();
    }

    public async Task<IReadOnlyList<AdminLaboratoryResponse>> GetLaboratoriesAsync(
        CancellationToken cancellationToken)
    {
        var rows = await (
            from laboratory in db.Laboratories.AsNoTracking()
            join user in db.Users.AsNoTracking()
                on laboratory.Id equals user.LaboratoryId
            join registration in db.Registrations.AsNoTracking()
                on laboratory.Id equals registration.LaboratoryId
            where registration.Status == "APPROVED"
            orderby laboratory.Name
            select new { laboratory, user, registration })
            .ToListAsync(cancellationToken);
        return rows.Select(row => new AdminLaboratoryResponse(
            row.laboratory.Id,
            row.registration.Id,
            row.user.Id,
            row.laboratory.Name,
            row.laboratory.Type,
            row.laboratory.Status,
            row.user.FullName,
            row.user.Email,
            row.laboratory.PhoneCountryCode,
            row.laboratory.PhoneNumber,
            row.laboratory.City,
            row.laboratory.State,
            row.laboratory.Country,
            row.laboratory.PostalCode,
            row.laboratory.LicenceNumber,
            row.laboratory.IssuingAuthority,
            row.laboratory.LicenceIssuedOn,
            row.laboratory.LicenceExpiresOn,
            ApiDateTime.ToOffset(row.laboratory.CreatedAt),
            ApiDateTime.ToOffset(row.registration.DecidedAt)))
            .ToArray();
    }

    public async Task<AdminLaboratoryResponse?> GetLaboratoryAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken)
        => (await GetLaboratoriesAsync(cancellationToken))
            .SingleOrDefault(item => item.Id == laboratoryId);

    public async Task<IReadOnlyList<AdminRegistrationResponse>> GetRegistrationsAsync(
        CancellationToken cancellationToken)
    {
        var rows = await (
            from registration in db.Registrations.AsNoTracking()
            join laboratory in db.Laboratories.AsNoTracking()
                on registration.LaboratoryId equals laboratory.Id
            join user in db.Users.AsNoTracking()
                on registration.SubmittedByUserId equals user.Id
            orderby registration.SubmittedAt descending
            select new { registration, laboratory, user })
            .ToListAsync(cancellationToken);
        return rows.Select(row => new AdminRegistrationResponse(
            row.registration.Id,
            row.laboratory.Id,
            row.user.Id,
            row.laboratory.Name,
            row.laboratory.Type,
            row.registration.Status,
            row.user.FullName,
            row.user.Email,
            row.laboratory.PhoneCountryCode,
            row.laboratory.PhoneNumber,
            row.laboratory.StreetAddress,
            row.laboratory.City,
            row.laboratory.State,
            row.laboratory.Country,
            row.laboratory.PostalCode,
            row.laboratory.LicenceNumber,
            row.laboratory.IssuingAuthority,
            row.laboratory.LicenceIssuedOn,
            row.laboratory.LicenceExpiresOn,
            row.registration.SubmissionAttempt,
            row.registration.AdminRemark,
            ApiDateTime.ToOffset(row.registration.SubmittedAt),
            ApiDateTime.ToOffset(row.registration.DecidedAt)))
            .ToArray();
    }

    public async Task<AdminRegistrationResponse?> GetRegistrationAsync(
        Guid registrationId,
        CancellationToken cancellationToken)
    {
        var row = await (
            from registration in db.Registrations.AsNoTracking()
            join laboratory in db.Laboratories.AsNoTracking()
                on registration.LaboratoryId equals laboratory.Id
            join user in db.Users.AsNoTracking()
                on registration.SubmittedByUserId equals user.Id
            where registration.Id == registrationId
            select new { registration, laboratory, user })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : new AdminRegistrationResponse(
            row.registration.Id,
            row.laboratory.Id,
            row.user.Id,
            row.laboratory.Name,
            row.laboratory.Type,
            row.registration.Status,
            row.user.FullName,
            row.user.Email,
            row.laboratory.PhoneCountryCode,
            row.laboratory.PhoneNumber,
            row.laboratory.StreetAddress,
            row.laboratory.City,
            row.laboratory.State,
            row.laboratory.Country,
            row.laboratory.PostalCode,
            row.laboratory.LicenceNumber,
            row.laboratory.IssuingAuthority,
            row.laboratory.LicenceIssuedOn,
            row.laboratory.LicenceExpiresOn,
            row.registration.SubmissionAttempt,
            row.registration.AdminRemark,
            ApiDateTime.ToOffset(row.registration.SubmittedAt),
            ApiDateTime.ToOffset(row.registration.DecidedAt));
    }

    public async Task SetLaboratoryStatusAsync(
        Guid laboratoryId,
        Guid adminId,
        string status,
        string? reason,
        CancellationToken cancellationToken)
    {
        var laboratory = await db.Laboratories.SingleOrDefaultAsync(
            item => item.Id == laboratoryId,
            cancellationToken) ?? throw new KeyNotFoundException("Laboratory not found.");
        var registration = await db.Registrations
            .Where(item => item.LaboratoryId == laboratoryId && item.Status == "APPROVED")
            .OrderByDescending(item => item.DecidedAt)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("Only approved laboratories can change account status.");
        var user = await db.Users.SingleAsync(
            item => item.Id == registration.SubmittedByUserId,
            cancellationToken);

        laboratory.Status = status;
        laboratory.UpdatedAt = DateTime.UtcNow;
        user.Status = status == "ACTIVE" ? "APPROVED" : "INACTIVE";
        user.UpdatedAt = DateTime.UtcNow;
        db.RegistrationStatusHistory.Add(new()
        {
            RegistrationId = registration.Id,
            ChangedByUserId = adminId,
            Status = status == "ACTIVE" ? "LABORATORY_ACTIVATED" : "LABORATORY_DEACTIVATED",
            Remark = reason?.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DecideRegistrationAsync(
        Guid registrationId,
        Guid adminId,
        bool approve,
        string? remark,
        CancellationToken cancellationToken)
    {
        if (!await db.Registrations.AnyAsync(item => item.Id == registrationId, cancellationToken))
            throw new KeyNotFoundException("Registration not found.");

        cancellationToken.ThrowIfCancellationRequested();
        await verificationService.DecideAsync(registrationId, adminId, approve, remark);
    }

    public async Task<AdminOverviewResponse> GetOverviewAsync(CancellationToken cancellationToken)
        => new(
            await db.Registrations.CountAsync(item => item.Status == "PENDING", cancellationToken),
            await db.Laboratories.CountAsync(cancellationToken),
            await db.Users.CountAsync(cancellationToken),
            await db.Bookings.CountAsync(cancellationToken),
            await db.Reports.CountAsync(cancellationToken),
            await db.Registrations.CountAsync(
                item => item.Status == "APPROVED" && db.Laboratories.Any(lab =>
                    lab.Id == item.LaboratoryId && lab.Type == "REQUESTER"),
                cancellationToken),
            await db.Registrations.CountAsync(
                item => item.Status == "APPROVED" && db.Laboratories.Any(lab =>
                    lab.Id == item.LaboratoryId && lab.Type == "PROVIDER"),
                cancellationToken),
            await db.Laboratories.CountAsync(item => item.Status == "ACTIVE", cancellationToken),
            await db.Laboratories.CountAsync(item => item.Status == "INACTIVE", cancellationToken),
            await db.Registrations.CountAsync(item => item.Status == "REJECTED", cancellationToken));
}
