using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Route("api/equipment")]
public sealed class EquipmentController(
    ICatalogApiService catalogService,
    IUploadStorage uploadStorage) : ApiControllerBase
{
    /// <summary>Returns the stored image for published equipment or equipment owned by the authenticated provider.</summary>
    [AllowAnonymous]
    [HttpGet("{equipmentId:guid}/image")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImage(
        Guid equipmentId,
        CancellationToken cancellationToken)
    {
        var ownerLaboratoryId = User.IsInRole("PROVIDER") ? CurrentLaboratoryId : (Guid?)null;
        var image = await catalogService.GetEquipmentImageAsync(
            equipmentId, ownerLaboratoryId, cancellationToken);
        if (image is null)
            return NotFound();

        return File(uploadStorage.OpenRead(image.StorageKey), image.ContentType);
    }

    /// <summary>Uploads or replaces an image for equipment owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPut("{equipmentId:guid}/image")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentResponse>> UploadImage(
        Guid equipmentId,
        IFormFile file,
        CancellationToken cancellationToken)
        => Ok(await catalogService.UpdateEquipmentImageAsync(
            CurrentLaboratoryId, equipmentId, file, cancellationToken));

    /// <summary>Lists published equipment, optionally filtered by laboratory.</summary>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EquipmentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EquipmentResponse>>> GetEquipment(
        [FromQuery] Guid? laboratoryId,
        CancellationToken cancellationToken)
        => Ok(await catalogService.GetEquipmentsAsync(laboratoryId, publicOnly: true, cancellationToken));

    /// <summary>Gets published equipment details.</summary>
    [AllowAnonymous]
    [HttpGet("{equipmentId:guid}")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentResponse>> GetEquipmentById(
        Guid equipmentId,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.GetEquipmentAsync(equipmentId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Lists all equipment managed by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<EquipmentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EquipmentResponse>>> GetMyEquipment(
        CancellationToken cancellationToken)
        => Ok(await catalogService.GetEquipmentsAsync(
            CurrentLaboratoryId, publicOnly: false, cancellationToken));

    /// <summary>Gets any equipment managed by the authenticated provider, including drafts.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("mine/{equipmentId:guid}")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentResponse>> GetMyEquipmentById(
        Guid equipmentId,
        CancellationToken cancellationToken)
    {
        var result = (await catalogService.GetEquipmentsAsync(
            CurrentLaboratoryId, publicOnly: false, cancellationToken))
            .FirstOrDefault(item => item.Id == equipmentId);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Creates equipment for the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPost]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EquipmentResponse>> CreateEquipment(
        [FromBody] CreateEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.CreateEquipmentAsync(
            CurrentLaboratoryId, request, cancellationToken);
        return CreatedAtAction(nameof(GetMyEquipmentById), new { equipmentId = result.Id }, result);
    }

    /// <summary>Updates equipment owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPut("{equipmentId:guid}")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentResponse>> UpdateEquipment(
        Guid equipmentId,
        [FromBody] UpdateEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.UpdateEquipmentAsync(
            CurrentLaboratoryId, equipmentId, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Deletes equipment owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpDelete("{equipmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEquipment(
        Guid equipmentId,
        CancellationToken cancellationToken)
        => await catalogService.DeleteEquipmentAsync(
            CurrentLaboratoryId, equipmentId, cancellationToken)
            ? NoContent()
            : NotFound();
}
