using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Authorize]
[Route("api/bookings")]
public sealed class BookingsController(IBookingApiService bookingService) : ApiControllerBase
{
    /// <summary>Creates a booking for the authenticated requester.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpPost]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<BookingResponse>> CreateBooking(
        [FromBody] CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.CreateBookingAsync(
            CurrentLaboratoryId, CurrentUserId, request, cancellationToken);
        return CreatedAtAction(nameof(GetBooking), new { bookingId = result.Id }, result);
    }

    /// <summary>Lists bookings requested by the authenticated requester.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<BookingResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetMyBookings(
        CancellationToken cancellationToken)
        => Ok(await bookingService.GetRequesterBookingsAsync(CurrentLaboratoryId, cancellationToken));

    /// <summary>Lists bookings assigned to the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("provider")]
    [ProducesResponseType<IReadOnlyList<BookingResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetProviderBookings(
        CancellationToken cancellationToken)
        => Ok(await bookingService.GetProviderBookingsAsync(CurrentLaboratoryId, cancellationToken));

    /// <summary>Gets a booking when the authenticated user's laboratory is a participant.</summary>
    [Authorize(Roles = "REQUESTER,PROVIDER")]
    [HttpGet("{bookingId:guid}")]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingResponse>> GetBooking(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var result = await bookingService.GetBookingAsync(bookingId, cancellationToken);
        if (result is null)
            return NotFound();

        var ownsBooking = User.IsInRole("PROVIDER")
            ? result.ProviderLaboratoryId == CurrentLaboratoryId
            : result.RequesterLaboratoryId == CurrentLaboratoryId;
        return ownsBooking ? Ok(result) : NotFound();
    }

    /// <summary>Approves a pending booking for the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPost("{bookingId:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        await bookingService.ApproveBookingAsync(
            CurrentLaboratoryId, CurrentUserId, bookingId, cancellationToken);
        return NoContent();
    }

    /// <summary>Rejects a pending booking for the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPost("{bookingId:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reject(
        Guid bookingId,
        [FromBody] RejectBookingRequest request,
        CancellationToken cancellationToken)
    {
        await bookingService.RejectBookingAsync(
            CurrentLaboratoryId, CurrentUserId, bookingId, request.Reason, cancellationToken);
        return NoContent();
    }

    /// <summary>Cancels a booking owned by the authenticated requester.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpPost("{bookingId:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        await bookingService.CancelBookingAsync(
            CurrentLaboratoryId, CurrentUserId, bookingId, cancellationToken);
        return NoContent();
    }
}
