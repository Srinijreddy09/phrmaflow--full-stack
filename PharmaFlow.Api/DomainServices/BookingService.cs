using PharmaFlow.Api.Models;
using PharmaFlow.Api.Repositories;

namespace PharmaFlow.Api.DomainServices;

public class BookingService
{
    private readonly BookingRepository _repository;
    public BookingService(BookingRepository repository) => _repository = repository;

    public Task<Guid> CreateAsync(Booking booking)
    {
        if (booking.AgreedPrice < 0) throw new ArgumentException("Agreed price cannot be negative.");
        booking.Status = "PENDING_PROVIDER_APPROVAL";
        booking.PaymentStatus = "Unpaid";
        booking.Currency = string.IsNullOrWhiteSpace(booking.Currency) ? "INR" : booking.Currency.ToUpperInvariant();
        return _repository.CreateAsync(booking);
    }

    public Task<List<Booking>> GetAllAsync() => _repository.GetAllAsync();

    public Task<bool> ApproveAsync(Booking booking)
    {
        booking.Status = "BOOKING_CONFIRMED";
        booking.DecisionReason = null;
        return _repository.UpdateAsync(booking);
    }

    public Task<bool> RejectAsync(Booking booking, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10) throw new ArgumentException("A clear rejection reason of at least 10 characters is required.");
        booking.Status = "BOOKING_REJECTED";
        booking.DecisionReason = reason.Trim();
        return _repository.UpdateAsync(booking);
    }

    public Task<bool> CancelAsync(Booking booking)
    {
        booking.Status = "CANCELLED";
        booking.CancelledAt = DateTime.UtcNow;
        return _repository.UpdateAsync(booking);
    }

    public Task<bool> DeleteAsync(Guid id) => _repository.DeleteAsync(id);
}
