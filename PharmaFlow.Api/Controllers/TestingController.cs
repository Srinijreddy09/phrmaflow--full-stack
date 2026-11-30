using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Authorize(Roles = "REQUESTER,PROVIDER")]
[Route("api/testing")]
public sealed class TestingController(IBookingApiService bookingService) : ApiControllerBase
{
    /// <summary>Gets sample details for a booking owned by the authenticated requester.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpGet("bookings/{bookingId:guid}/sample")]
    [ProducesResponseType<BookingSampleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingSampleResponse>> GetSample(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.GetSampleAsync(
            CurrentLaboratoryId, provider: false, bookingId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Gets sample details for a booking assigned to the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("provider/bookings/{bookingId:guid}/sample")]
    [ProducesResponseType<BookingSampleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingSampleResponse>> GetProviderSample(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.GetSampleAsync(
            CurrentLaboratoryId, provider: true, bookingId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Submits or updates sample details for a confirmed booking.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpPut("bookings/{bookingId:guid}/sample")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SubmitSample(
        Guid bookingId,
        [FromBody] SubmitSampleRequest request,
        CancellationToken cancellationToken)
    {
        await bookingService.SubmitSampleAsync(
            CurrentLaboratoryId, CurrentUserId, bookingId, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Marks a confirmed booking's sample as dispatched.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpPost("bookings/{bookingId:guid}/dispatch")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkDispatched(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        await bookingService.MarkSampleDispatchedAsync(
            CurrentLaboratoryId, CurrentUserId, bookingId, cancellationToken);
        return NoContent();
    }

    /// <summary>Advances a testing booking to its next workflow stage.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPost("bookings/{bookingId:guid}/next-stage")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MoveToNextStage(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        await bookingService.MoveTestingToNextStageAsync(
            CurrentLaboratoryId, CurrentUserId, bookingId, cancellationToken);
        return NoContent();
    }

    /// <summary>Gets testing-status history visible to the booking's requester or provider.</summary>
    [HttpGet("bookings/{bookingId:guid}/history")]
    [ProducesResponseType<IReadOnlyList<BookingStatusHistoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookingStatusHistoryResponse>>> GetHistory(
        Guid bookingId,
        CancellationToken cancellationToken)
        => Ok(await bookingService.GetHistoryAsync(
            CurrentLaboratoryId,
            provider: User.IsInRole("PROVIDER"),
            bookingId,
            cancellationToken));
}
