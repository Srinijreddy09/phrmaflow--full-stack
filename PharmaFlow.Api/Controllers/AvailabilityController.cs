using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Route("api/availability")]
public sealed class AvailabilityController(ICatalogApiService catalogService) : ApiControllerBase
{
    /// <summary>Lists available slots for a service or provider laboratory.</summary>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AvailabilitySlotResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AvailabilitySlotResponse>>> GetAvailability(
        [FromQuery] Guid? serviceId,
        [FromQuery] Guid? laboratoryId,
        CancellationToken cancellationToken)
        => Ok(await catalogService.GetAvailabilityAsync(
            serviceId, laboratoryId, availableOnly: true, cancellationToken));

    /// <summary>Lists all slots managed by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<AvailabilitySlotResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AvailabilitySlotResponse>>> GetMyAvailability(
        [FromQuery] Guid? serviceId,
        CancellationToken cancellationToken)
        => Ok(await catalogService.GetAvailabilityAsync(
            serviceId, CurrentLaboratoryId, availableOnly: false, cancellationToken));

    /// <summary>Gets a slot managed by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("mine/{slotId:guid}")]
    [ProducesResponseType<AvailabilitySlotResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvailabilitySlotResponse>> GetMyAvailabilityById(
        Guid slotId,
        CancellationToken cancellationToken)
    {
        var result = (await catalogService.GetAvailabilityAsync(
            null, CurrentLaboratoryId, availableOnly: false, cancellationToken))
            .FirstOrDefault(item => item.Id == slotId);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Creates an availability slot for a service owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPost]
    [ProducesResponseType<AvailabilitySlotResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AvailabilitySlotResponse>> CreateAvailability(
        [FromBody] CreateAvailabilitySlotRequest request,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.CreateAvailabilityAsync(
            CurrentLaboratoryId, request, cancellationToken);
        return CreatedAtAction(
            nameof(GetMyAvailabilityById),
            new { slotId = result.Id },
            result);
    }

    /// <summary>Updates a slot owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPut("{slotId:guid}")]
    [ProducesResponseType<AvailabilitySlotResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvailabilitySlotResponse>> UpdateAvailability(
        Guid slotId,
        [FromBody] UpdateAvailabilitySlotRequest request,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.UpdateAvailabilityAsync(
            CurrentLaboratoryId, slotId, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Deletes a slot owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpDelete("{slotId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAvailability(
        Guid slotId,
        CancellationToken cancellationToken)
        => await catalogService.DeleteAvailabilityAsync(
            CurrentLaboratoryId, slotId, cancellationToken)
            ? NoContent()
            : NotFound();
}
