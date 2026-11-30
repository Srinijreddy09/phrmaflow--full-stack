using Microsoft.EntityFrameworkCore;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Data;
using PharmaFlow.Api.Models;
using PharmaFlow.Api.DomainServices;

namespace PharmaFlow.Api.Services;

public sealed class ReportApiService(
    AppDbContext db,
    TestingService testingService,
    WorkflowService workflow,
    IUploadStorage uploadStorage) : IReportApiService
{
    public async Task<IReadOnlyList<ReportResponse>> GetRequesterReportsAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken)
    {
        var rows = await db.Reports.AsNoTracking()
            .Where(report => db.Bookings.Any(booking =>
                booking.Id == report.BookingId &&
                booking.RequesterLaboratoryId == laboratoryId))
            .OrderByDescending(report => report.UploadedAt)
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
            return Array.Empty<ReportResponse>();
        return rows.Select(ToResponse).ToArray();
    }

    public async Task<IReadOnlyList<ReportResponse>> GetProviderReportsAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken)
    {
        var rows = await db.Reports.AsNoTracking()
            .Where(report => db.Bookings.Any(booking =>
                booking.Id == report.BookingId &&
                db.Services.Any(service =>
                    service.Id == booking.ServiceId &&
                    db.Equipment.Any(equipment =>
                        equipment.Id == service.EquipmentId &&
                        equipment.LaboratoryId == laboratoryId))))
            .OrderByDescending(report => report.UploadedAt)
            .ToListAsync(cancellationToken);

        return rows.Select(ToResponse).ToArray();
    }

    public async Task<ReportResponse?> GetReportAsync(
        Guid reportId,
        Guid laboratoryId,
        bool provider,
        CancellationToken cancellationToken)
    {
        var report = await db.Reports.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == reportId &&
                        db.Bookings.Any(booking =>
                            booking.Id == item.BookingId &&
                            (provider
                                ? db.Services.Any(service =>
                                    service.Id == booking.ServiceId &&
                                    db.Equipment.Any(equipment =>
                                        equipment.Id == service.EquipmentId &&
                                        equipment.LaboratoryId == laboratoryId))
                                : booking.RequesterLaboratoryId == laboratoryId)),
                cancellationToken);
        return report is null ? null : ToResponse(report);
    }

    public async Task<ReportResponse> UploadReportAsync(
        Guid providerLaboratoryId,
        Guid userId,
        CreateReportRequest request,
        CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == request.BookingId &&
                        item.Status == "TESTING_COMPLETED" &&
                        db.Services.Any(service =>
                            service.Id == item.ServiceId &&
                            db.Equipment.Any(equipment =>
                                equipment.Id == service.EquipmentId &&
                                equipment.LaboratoryId == providerLaboratoryId)),
                cancellationToken)
            ?? throw new InvalidOperationException("A report can be uploaded only for this provider's completed booking.");

        var upload = await uploadStorage.StoreAsync(request.File, cancellationToken);
        var reportCreated = false;
        try
        {
            var report = new Report
            {
                BookingId = booking.Id,
                UploadedByUserId = userId,
                Title = request.Title.Trim(),
                Description = request.Description,
                StorageKey = upload.Key,
                OriginalFilename = upload.OriginalFilename,
                ContentType = upload.ContentType,
                FileSizeBytes = upload.FileSizeBytes
            };

            var reportId = await testingService.UploadReportAsync(booking, report);
            reportCreated = true;
            cancellationToken.ThrowIfCancellationRequested();
            await workflow.ExecuteAsync(
                """
                INSERT INTO dev.booking_status_history
                    (id,booking_id,changed_by_user_id,status,note,created_at)
                VALUES(@id,@booking,@user,'SERVICE_COMPLETED','Final report uploaded.',CURRENT_TIMESTAMP)
                """,
                ("id", Guid.NewGuid()),
                ("booking", booking.Id),
                ("user", userId));

            var created = await db.Reports.AsNoTracking()
                .SingleAsync(item => item.Id == reportId, cancellationToken);
            return ToResponse(created);
        }
        finally
        {
            if (!reportCreated)
                uploadStorage.Delete(upload.Key);
        }
    }

    public async Task<StoredDocument?> GetReportFileAsync(
        Guid reportId,
        Guid laboratoryId,
        bool provider,
        CancellationToken cancellationToken)
    {
        var report = await db.Reports.AsNoTracking()
            .Where(item => item.Id == reportId &&
                           db.Bookings.Any(booking =>
                               booking.Id == item.BookingId &&
                               (provider
                                   ? db.Services.Any(service =>
                                       service.Id == booking.ServiceId &&
                                       db.Equipment.Any(equipment =>
                                           equipment.Id == service.EquipmentId &&
                                           equipment.LaboratoryId == laboratoryId))
                                   : booking.RequesterLaboratoryId == laboratoryId)))
            .SingleOrDefaultAsync(cancellationToken);
        return report is null
            ? null
            : new StoredDocument(report.StorageKey, report.OriginalFilename, report.ContentType);
    }

    private static ReportResponse ToResponse(Report report)
        => new(
            report.Id,
            report.BookingId,
            report.Title,
            report.Description,
            report.OriginalFilename,
            report.ContentType,
            report.FileSizeBytes,
            ApiDateTime.ToOffset(report.UploadedAt));
}
