using Microsoft.EntityFrameworkCore;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Data;
using PharmaFlow.Api.Models;
using PharmaFlow.Api.Repositories;
using PharmaFlow.Api.DomainServices;

namespace PharmaFlow.Api.Services;

public sealed class BookingApiService(
    AppDbContext db,
    BookingService bookingService,
    TestingService testingService,
    WorkflowService workflow) : IBookingApiService
{
    private sealed record BookingView(
        Booking Booking,
        string RequesterName,
        Guid ProviderLaboratoryId,
        string ProviderName,
        string EquipmentName,
        string ServiceName,
        AvailabilitySlot Slot);

    public async Task<BookingResponse> CreateBookingAsync(
        Guid requesterLaboratoryId,
        Guid requesterUserId,
        CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var service = await db.Services.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == request.ServiceId &&
                        item.Status == "ACTIVE" &&
                        db.Equipment.Any(equipment =>
                            equipment.Id == item.EquipmentId &&
                            equipment.Status == "ACTIVE" &&
                            !equipment.IsDraft &&
                            equipment.LaboratoryId != requesterLaboratoryId &&
                            db.Laboratories.Any(laboratory =>
                                laboratory.Id == equipment.LaboratoryId &&
                                laboratory.Status == "ACTIVE")),
                cancellationToken)
            ?? throw new KeyNotFoundException("The selected service is not available.");

        var slot = await db.AvailabilitySlots.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == request.AvailabilitySlotId &&
                        item.ServiceId == request.ServiceId &&
                        item.Status == "AVAILABLE",
                cancellationToken)
            ?? throw new InvalidOperationException("The selected availability slot is not available.");

        var booking = new Booking
        {
            RequesterLaboratoryId = requesterLaboratoryId,
            ServiceId = service.Id,
            AvailabilitySlotId = slot.Id,
            AgreedPrice = service.Price,
            Currency = service.Currency
        };
        cancellationToken.ThrowIfCancellationRequested();
        var bookingId = await bookingService.CreateAsync(booking);
        var slotHeld = false;
        var complete = false;

        try
        {
            var updated = await workflow.ExecuteAsync(
                "UPDATE dev.availability_slots SET status='HELD',updated_at=CURRENT_TIMESTAMP WHERE id=@id AND status='AVAILABLE'",
                ("id", slot.Id));
            slotHeld = updated > 0;
            if (!slotHeld)
                throw new InvalidOperationException("The selected availability slot has already been booked.");

            await AddHistoryAsync(
                bookingId,
                requesterUserId,
                "PENDING_PROVIDER_APPROVAL",
                "Booking created.",
                cancellationToken);
            complete = true;
        }
        finally
        {
            if (!complete)
            {
                await bookingService.DeleteAsync(bookingId);
                if (slotHeld)
                {
                    await workflow.ExecuteAsync(
                        "UPDATE dev.availability_slots SET status='AVAILABLE',updated_at=CURRENT_TIMESTAMP WHERE id=@id AND status='HELD'",
                        ("id", slot.Id));
                }
            }
        }

        return await GetBookingAsync(bookingId, cancellationToken)
            ?? throw new KeyNotFoundException("The created booking could not be reloaded.");
    }

    public async Task<IReadOnlyList<BookingResponse>> GetRequesterBookingsAsync(
        Guid requesterLaboratoryId,
        CancellationToken cancellationToken)
    {
        var rows = await BookingViews(requesterLaboratoryId: requesterLaboratoryId)
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
            return Array.Empty<BookingResponse>();
        return rows.Select(ToResponse).ToArray();
    }

    public async Task<IReadOnlyList<BookingResponse>> GetProviderBookingsAsync(
        Guid providerLaboratoryId,
        CancellationToken cancellationToken)
    {
        var rows = await BookingViews(providerLaboratoryId: providerLaboratoryId)
            .ToListAsync(cancellationToken);

        return rows.Select(ToResponse).ToArray();
    }

    public async Task<BookingResponse?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var row = await BookingViews(bookingId: bookingId)
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : ToResponse(row);
    }

    public async Task ApproveBookingAsync(
        Guid providerLaboratoryId,
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await GetProviderBookingEntityAsync(providerLaboratoryId, bookingId, cancellationToken);
        if (booking is null)
            throw new KeyNotFoundException("Booking not found for this provider.");
        if (booking.Status != "PENDING_PROVIDER_APPROVAL")
            throw new InvalidOperationException("Only pending bookings can be approved.");
        if (booking.PaymentStatus != "Paid")
            throw new InvalidOperationException("Requester payment must be completed before this booking can be approved.");

        cancellationToken.ThrowIfCancellationRequested();
        if (!await bookingService.ApproveAsync(booking))
            throw new KeyNotFoundException("Booking not found.");
        await AddHistoryAsync(bookingId, userId, booking.Status, null, cancellationToken);
    }

    public async Task RejectBookingAsync(
        Guid providerLaboratoryId,
        Guid userId,
        Guid bookingId,
        string reason,
        CancellationToken cancellationToken)
    {
        var booking = await GetProviderBookingEntityAsync(providerLaboratoryId, bookingId, cancellationToken);
        if (booking is null)
            throw new KeyNotFoundException("Booking not found for this provider.");
        if (booking.Status != "PENDING_PROVIDER_APPROVAL")
            throw new InvalidOperationException("Only pending bookings can be rejected.");

        cancellationToken.ThrowIfCancellationRequested();
        if (!await bookingService.RejectAsync(booking, reason))
            throw new KeyNotFoundException("Booking not found.");
        await AddHistoryAsync(bookingId, userId, booking.Status, reason.Trim(), cancellationToken);
    }

    public async Task CancelBookingAsync(
        Guid requesterLaboratoryId,
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == bookingId && item.RequesterLaboratoryId == requesterLaboratoryId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Booking not found for this requester.");

        cancellationToken.ThrowIfCancellationRequested();
        if (!await bookingService.CancelAsync(booking))
            throw new KeyNotFoundException("Booking not found.");
        await AddHistoryAsync(bookingId, userId, booking.Status, null, cancellationToken);
    }

    public async Task<BookingSampleResponse?> GetSampleAsync(
        Guid laboratoryId,
        bool provider,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        if (!await db.Bookings.AnyAsync(
                item => item.Id == bookingId &&
                    (provider
                        ? db.Services.Any(service =>
                            service.Id == item.ServiceId &&
                            db.Equipment.Any(equipment =>
                                equipment.Id == service.EquipmentId &&
                                equipment.LaboratoryId == laboratoryId))
                        : item.RequesterLaboratoryId == laboratoryId),
                cancellationToken))
            return null;

        return await db.BookingSamples.AsNoTracking()
            .Where(item => item.BookingId == bookingId)
            .Select(item => new BookingSampleResponse(
                item.Id,
                item.BookingId,
                item.SampleName,
                item.SampleType,
                item.Quantity,
                item.Unit,
                item.HandlingInstructions))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task SubmitSampleAsync(
        Guid requesterLaboratoryId,
        Guid userId,
        Guid bookingId,
        SubmitSampleRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var count = await workflow.ExecuteAsync(
            """
            WITH eligible AS (
                SELECT id
                FROM dev.bookings
                WHERE id=@booking
                  AND requester_laboratory_id=@laboratory
                  AND status='BOOKING_CONFIRMED'
            ),
            saved_sample AS (
                INSERT INTO dev.booking_samples
                    (id,booking_id,sample_name,sample_type,quantity,unit,handling_instructions)
                SELECT @sample,eligible.id,@name,@type,@quantity,@unit,@instructions
                FROM eligible
                ON CONFLICT(booking_id) DO UPDATE SET
                    sample_name=EXCLUDED.sample_name,
                    sample_type=EXCLUDED.sample_type,
                    quantity=EXCLUDED.quantity,
                    unit=EXCLUDED.unit,
                    handling_instructions=EXCLUDED.handling_instructions
                RETURNING booking_id
            ),
            changed AS (
                UPDATE dev.bookings
                SET status='SAMPLE_SUBMITTED',updated_at=CURRENT_TIMESTAMP
                FROM saved_sample
                WHERE dev.bookings.id=saved_sample.booking_id
                RETURNING dev.bookings.id
            )
            INSERT INTO dev.booking_status_history
                (id,booking_id,changed_by_user_id,status,note,created_at)
            SELECT @history,id,@user,'SAMPLE_SUBMITTED','Sample details submitted.',CURRENT_TIMESTAMP
            FROM changed
            """,
            ("booking", bookingId),
            ("laboratory", requesterLaboratoryId),
            ("sample", Guid.NewGuid()),
            ("name", request.SampleName.Trim()),
            ("type", request.SampleType.Trim()),
            ("quantity", request.Quantity),
            ("unit", request.Unit.Trim()),
            ("instructions", request.HandlingInstructions),
            ("history", Guid.NewGuid()),
            ("user", userId));

        if (count == 0)
            throw new InvalidOperationException("Sample details can be submitted only for a confirmed booking.");
    }

    public async Task MarkSampleDispatchedAsync(
        Guid requesterLaboratoryId,
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var count = await workflow.ExecuteAsync(
            """
            WITH changed AS (
                UPDATE dev.bookings
                SET status='SAMPLE_DISPATCHED',updated_at=CURRENT_TIMESTAMP
                WHERE id=@booking
                  AND requester_laboratory_id=@laboratory
                  AND status IN ('BOOKING_CONFIRMED','SAMPLE_SUBMITTED')
                RETURNING id
            )
            INSERT INTO dev.booking_status_history
                (id,booking_id,changed_by_user_id,status,note,created_at)
            SELECT @history,id,@user,'SAMPLE_DISPATCHED','Sample dispatched.',CURRENT_TIMESTAMP
            FROM changed
            """,
            ("booking", bookingId),
            ("laboratory", requesterLaboratoryId),
            ("history", Guid.NewGuid()),
            ("user", userId));
        if (count == 0)
            throw new InvalidOperationException("Only confirmed bookings can be marked as dispatched.");
    }

    public async Task<IReadOnlyList<BookingStatusHistoryResponse>> GetHistoryAsync(
        Guid laboratoryId,
        bool provider,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var ownsBooking = provider
            ? await db.Bookings.AnyAsync(
                booking => booking.Id == bookingId &&
                           db.Services.Any(service =>
                               service.Id == booking.ServiceId &&
                               db.Equipment.Any(equipment =>
                                   equipment.Id == service.EquipmentId &&
                                   equipment.LaboratoryId == laboratoryId)),
                cancellationToken)
            : await db.Bookings.AnyAsync(
                booking => booking.Id == bookingId &&
                           booking.RequesterLaboratoryId == laboratoryId,
                cancellationToken);
        if (!ownsBooking)
            throw new KeyNotFoundException("Booking not found for this laboratory.");

        var history = await db.BookingStatusHistory.AsNoTracking()
            .Where(item => item.BookingId == bookingId)
            .OrderBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
        return history.Select(item => new BookingStatusHistoryResponse(
            item.Id,
            item.Status,
            item.Note,
            ApiDateTime.ToOffset(item.CreatedAt))).ToArray();
    }

    public async Task MoveTestingToNextStageAsync(
        Guid providerLaboratoryId,
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await GetProviderBookingEntityAsync(providerLaboratoryId, bookingId, cancellationToken);
        if (booking is null)
            throw new KeyNotFoundException("Booking not found for this provider.");

        cancellationToken.ThrowIfCancellationRequested();
        await testingService.MoveToNextStageAsync(booking);
        await AddHistoryAsync(bookingId, userId, booking.Status, null, cancellationToken);
    }

    private IQueryable<BookingView> BookingViews(
        Guid? requesterLaboratoryId = null,
        Guid? providerLaboratoryId = null,
        Guid? bookingId = null)
        => from booking in db.Bookings.AsNoTracking()
           join requester in db.Laboratories.AsNoTracking()
               on booking.RequesterLaboratoryId equals requester.Id
           join service in db.Services.AsNoTracking()
               on booking.ServiceId equals service.Id
           join equipment in db.Equipment.AsNoTracking()
               on service.EquipmentId equals equipment.Id
           join provider in db.Laboratories.AsNoTracking()
               on equipment.LaboratoryId equals provider.Id
           join slot in db.AvailabilitySlots.AsNoTracking()
               on booking.AvailabilitySlotId equals slot.Id
           where (!requesterLaboratoryId.HasValue ||
                  booking.RequesterLaboratoryId == requesterLaboratoryId.Value) &&
                 (!providerLaboratoryId.HasValue ||
                  equipment.LaboratoryId == providerLaboratoryId.Value) &&
                 (!bookingId.HasValue || booking.Id == bookingId.Value)
           orderby booking.RequestedAt descending
           select new BookingView(booking, requester.Name, provider.Id, provider.Name, equipment.Name, service.Name, slot);

    private async Task<Booking?> GetProviderBookingEntityAsync(
        Guid providerLaboratoryId,
        Guid bookingId,
        CancellationToken cancellationToken)
        => await db.Bookings.AsNoTracking()
            .SingleOrDefaultAsync(
                booking => booking.Id == bookingId &&
                           db.Services.Any(service =>
                               service.Id == booking.ServiceId &&
                               db.Equipment.Any(equipment =>
                                   equipment.Id == service.EquipmentId &&
                                   equipment.LaboratoryId == providerLaboratoryId)),
                cancellationToken);

    private async Task AddHistoryAsync(
        Guid bookingId,
        Guid userId,
        string status,
        string? note,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await workflow.ExecuteAsync(
            """
            INSERT INTO dev.booking_status_history
                (id,booking_id,changed_by_user_id,status,note,created_at)
            VALUES(@id,@booking,@user,@status,@note,CURRENT_TIMESTAMP)
            """,
            ("id", Guid.NewGuid()),
            ("booking", bookingId),
            ("user", userId),
            ("status", status),
            ("note", note));
    }

    private static BookingResponse ToResponse(BookingView view)
        => new(
            view.Booking.Id,
            view.Booking.RequesterLaboratoryId,
            view.ProviderLaboratoryId,
            view.Booking.ServiceId,
            view.Booking.AvailabilitySlotId,
            view.Slot.AvailableOn,
            view.Slot.StartsAt,
            view.Slot.EndsAt,
            view.RequesterName,
            view.ProviderName,
            view.EquipmentName,
            view.ServiceName,
            view.Booking.AgreedPrice,
            view.Booking.Currency,
            view.Booking.Status,
            view.Booking.PaymentStatus,
            view.Booking.DecisionReason,
            ApiDateTime.ToOffset(view.Booking.RequestedAt),
            ApiDateTime.ToOffset(view.Booking.UpdatedAt),
            ApiDateTime.ToOffset(view.Booking.CancelledAt));
}
