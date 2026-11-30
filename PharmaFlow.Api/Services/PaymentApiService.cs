using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Data;
using PharmaFlow.Api.Models;

namespace PharmaFlow.Api.Services;

public sealed class PaymentApiService(AppDbContext db) : IPaymentApiService
{
    private sealed record BookingPaymentView(
        Booking Booking,
        string ServiceName,
        string EquipmentName,
        string LaboratoryName,
        string StreetAddress,
        string City,
        string State,
        string PostalCode);

    public async Task<BookingPaymentSummaryResponse?> GetBookingSummaryAsync(
        Guid requesterLaboratoryId,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var view = await BookingPaymentViews(requesterLaboratoryId, bookingId)
            .SingleOrDefaultAsync(cancellationToken);
        if (view is null)
            return null;

        var payment = await db.Payments.AsNoTracking()
            .SingleOrDefaultAsync(item => item.BookingId == bookingId, cancellationToken);
        var amount = view.Booking.AgreedPrice;
        return new BookingPaymentSummaryResponse(
            view.Booking.Id,
            view.Booking.Status,
            view.Booking.PaymentStatus,
            view.ServiceName,
            view.EquipmentName,
            view.LaboratoryName,
            string.Join(", ", new[]
            {
                view.StreetAddress,
                view.City,
                view.State,
                view.PostalCode
            }.Where(value => !string.IsNullOrWhiteSpace(value))),
            amount,
            0m,
            amount,
            view.Booking.Currency,
            payment is null ? null : ToResponse(payment));
    }

    public async Task<PaymentResponse> ProcessPaymentAsync(
        Guid requesterLaboratoryId,
        Guid requesterUserId,
        CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.PaymentMethod is not ("UPI" or "Card" or "NetBanking"))
            throw new ArgumentException("Choose UPI, Card, or NetBanking as the payment method.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var booking = await db.Bookings
            .FromSqlInterpolated(
                $"SELECT * FROM dev.bookings WHERE id={request.BookingId} AND requester_laboratory_id={requesterLaboratoryId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (booking is null)
            throw new KeyNotFoundException("Booking not found for this requester.");

        var existingPayment = await db.Payments.AsNoTracking()
            .SingleOrDefaultAsync(item => item.BookingId == booking.Id, cancellationToken);
        if (existingPayment is not null)
        {
            if (existingPayment.Status == "Paid")
            {
                await transaction.CommitAsync(cancellationToken);
                return ToResponse(existingPayment);
            }

            throw new InvalidOperationException("A payment attempt already exists for this booking.");
        }

        if (booking.Status is "BOOKING_REJECTED" or "CANCELLED" or "CANCELLED_BY_REQUESTER" or "CANCELLED_BY_PROVIDER")
            throw new InvalidOperationException("Payment cannot be completed for a rejected or cancelled booking.");
        if (booking.PaymentStatus == "Paid")
            throw new InvalidOperationException("Booking is marked paid, but its payment receipt is unavailable. Contact support.");

        var providerLaboratoryId = await (
            from service in db.Services.AsNoTracking()
            join equipment in db.Equipment.AsNoTracking()
                on service.EquipmentId equals equipment.Id
            where service.Id == booking.ServiceId
            select (Guid?)equipment.LaboratoryId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("The booking's provider laboratory could not be found.");

        var now = DateTime.UtcNow;
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            RequesterUserId = requesterUserId,
            LaboratoryId = providerLaboratoryId,
            Amount = booking.AgreedPrice,
            Currency = booking.Currency,
            PaymentMethod = request.PaymentMethod,
            TransactionReference = CreateTransactionReference(now),
            Status = "Paid",
            PaidAt = now,
            CreatedAt = now
        };
        booking.PaymentStatus = "Paid";
        booking.UpdatedAt = now;
        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(payment);
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetRequesterPaymentsAsync(
        Guid requesterLaboratoryId,
        CancellationToken cancellationToken)
    {
        var payments = await db.Payments.AsNoTracking()
            .Where(item => db.Bookings.Any(booking =>
                booking.Id == item.BookingId &&
                booking.RequesterLaboratoryId == requesterLaboratoryId))
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
        return payments.Select(ToResponse).ToArray();
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetLaboratoryPaymentsAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken)
    {
        var payments = await db.Payments.AsNoTracking()
            .Where(item => item.LaboratoryId == laboratoryId)
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
        return payments.Select(ToResponse).ToArray();
    }

    private IQueryable<BookingPaymentView> BookingPaymentViews(
        Guid requesterLaboratoryId,
        Guid bookingId)
        => from booking in db.Bookings.AsNoTracking()
           join service in db.Services.AsNoTracking()
               on booking.ServiceId equals service.Id
           join equipment in db.Equipment.AsNoTracking()
               on service.EquipmentId equals equipment.Id
           join laboratory in db.Laboratories.AsNoTracking()
               on equipment.LaboratoryId equals laboratory.Id
           where booking.Id == bookingId &&
                 booking.RequesterLaboratoryId == requesterLaboratoryId
           select new BookingPaymentView(
               booking,
               service.Name,
               equipment.Name,
               laboratory.Name,
               laboratory.StreetAddress,
               laboratory.City,
               laboratory.State,
               laboratory.PostalCode);

    private static PaymentResponse ToResponse(Payment payment)
        => new(
            payment.Id,
            payment.BookingId,
            payment.Amount,
            payment.Currency,
            payment.PaymentMethod,
            payment.TransactionReference,
            payment.Status,
            ApiDateTime.ToOffset(payment.PaidAt),
            ApiDateTime.ToOffset(payment.CreatedAt));

    private static string CreateTransactionReference(DateTime date)
        => $"TXN-{date:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(3))}";
}
