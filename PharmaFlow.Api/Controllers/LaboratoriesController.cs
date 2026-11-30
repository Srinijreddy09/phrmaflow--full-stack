using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Route("api/laboratories")]
public sealed class LaboratoriesController(ICatalogApiService catalogService) : ApiControllerBase
{
    /// <summary>Searches active laboratories by name, city, or type.</summary>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<LaboratoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LaboratoryResponse>>> GetLaboratories(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
        => Ok(await catalogService.GetLaboratoriesAsync(search, cancellationToken));

    /// <summary>Gets an active laboratory profile.</summary>
    [AllowAnonymous]
    [HttpGet("{laboratoryId:guid}")]
    [ProducesResponseType<LaboratoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LaboratoryResponse>> GetLaboratory(
        Guid laboratoryId,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.GetLaboratoryAsync(laboratoryId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Gets the authenticated provider's laboratory profile.</summary>
    [Authorize(Roles = "PROVIDER,REQUESTER")]
    [HttpGet("me")]
    [ProducesResponseType<LaboratoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LaboratoryResponse>> GetMyLaboratory(
        CancellationToken cancellationToken)
    {
        var result = await catalogService.GetLaboratoryAsync(
            CurrentLaboratoryId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Updates the authenticated provider's laboratory profile.</summary>
    [Authorize(Roles = "PROVIDER,REQUESTER")]
    [HttpPut("me")]
    [ProducesResponseType<LaboratoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LaboratoryResponse>> UpdateMyLaboratory(
        [FromBody] UpdateLaboratoryProfileRequest request,
        CancellationToken cancellationToken)
        => Ok(await catalogService.UpdateMyLaboratoryAsync(
            CurrentLaboratoryId, request, cancellationToken));
}
