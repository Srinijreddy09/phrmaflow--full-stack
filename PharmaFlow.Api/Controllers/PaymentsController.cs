using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Authorize]
[Route("api/payments")]
public sealed class PaymentsController(IPaymentApiService paymentService) : ApiControllerBase
{
    /// <summary>Returns payment and price details for a requester-owned booking.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpGet("booking/{bookingId:guid}")]
    [ProducesResponseType<BookingPaymentSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingPaymentSummaryResponse>> GetBookingSummary(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var result = await paymentService.GetBookingSummaryAsync(
            CurrentLaboratoryId, bookingId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Records a simulated payment and returns its receipt.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpPost("process")]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentResponse>> ProcessPayment(
        [FromBody] CreatePaymentRequest request,
        CancellationToken cancellationToken)
        => Ok(await paymentService.ProcessPaymentAsync(
            CurrentLaboratoryId, CurrentUserId, request, cancellationToken));

    /// <summary>Lists payment receipts belonging to the authenticated requester laboratory.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpGet("my")]
    [ProducesResponseType<IReadOnlyList<PaymentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PaymentResponse>>> GetMyPayments(
        CancellationToken cancellationToken)
        => Ok(await paymentService.GetRequesterPaymentsAsync(
            CurrentLaboratoryId, cancellationToken));

    /// <summary>Lists receipts recorded for the authenticated provider laboratory.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("laboratory")]
    [ProducesResponseType<IReadOnlyList<PaymentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PaymentResponse>>> GetLaboratoryPayments(
        CancellationToken cancellationToken)
        => Ok(await paymentService.GetLaboratoryPaymentsAsync(
            CurrentLaboratoryId, cancellationToken));
}
