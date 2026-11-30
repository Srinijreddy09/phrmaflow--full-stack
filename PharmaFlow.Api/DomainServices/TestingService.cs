using PharmaFlow.Api.Models;
using PharmaFlow.Api.Repositories;

namespace PharmaFlow.Api.DomainServices;

public class TestingService
{
    private static readonly Dictionary<string, string> NextStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SAMPLE_DISPATCHED"] = "SAMPLE_RECEIVED",
        ["SAMPLE_RECEIVED"] = "TESTING_IN_PROGRESS",
        ["TESTING_IN_PROGRESS"] = "TESTING_COMPLETED"
    };

    private readonly BookingRepository _bookingRepository;
    private readonly ReportRepository _reportRepository;

    public TestingService(BookingRepository bookingRepository, ReportRepository reportRepository)
    {
        _bookingRepository = bookingRepository;
        _reportRepository = reportRepository;
    }

    public async Task<bool> MoveToNextStageAsync(Booking booking)
    {
        if (!NextStatuses.TryGetValue(booking.Status, out var nextStatus))
            throw new InvalidOperationException($"No automatic next testing stage is defined for {booking.Status}.");
        booking.Status = nextStatus;
        return await _bookingRepository.UpdateAsync(booking);
    }

    public async Task<Guid> UploadReportAsync(Booking booking, Report report)
    {
        if (!string.Equals(booking.Status, "TESTING_COMPLETED", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("A report can be uploaded only after testing is completed.");
        if (string.IsNullOrWhiteSpace(report.Title)) throw new ArgumentException("Report title is required.");
        if (report.FileSizeBytes <= 0) throw new ArgumentException("Report file size must be positive.");

        var reportId = await _reportRepository.CreateAsync(report);
        booking.Status = "SERVICE_COMPLETED";
        await _bookingRepository.UpdateAsync(booking);
        return reportId;
    }

    public Task<List<Report>> GetReportsAsync() => _reportRepository.GetAllAsync();
}
