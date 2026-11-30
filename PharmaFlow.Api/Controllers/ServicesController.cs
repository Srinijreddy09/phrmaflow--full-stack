using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Route("api/services")]
public sealed class ServicesController(ICatalogApiService catalogService) : ApiControllerBase
{
    /// <summary>Lists active services available in the public catalogue.</summary>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ServiceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceResponse>>> GetServices(
        [FromQuery] Guid? laboratoryId,
        CancellationToken cancellationToken)
        => Ok(await catalogService.GetServicesAsync(laboratoryId, cancellationToken));

    /// <summary>Gets an active service in the public catalogue.</summary>
    [AllowAnonymous]
    [HttpGet("{serviceId:guid}")]
    [ProducesResponseType<ServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResponse>> GetService(
        Guid serviceId,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.GetServiceAsync(serviceId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Lists all services managed by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<ServiceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceResponse>>> GetMyServices(
        CancellationToken cancellationToken)
        => Ok(await catalogService.GetServicesAsync(CurrentLaboratoryId, cancellationToken));

    /// <summary>Gets a service managed by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("mine/{serviceId:guid}")]
    [ProducesResponseType<ServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResponse>> GetMyService(
        Guid serviceId,
        CancellationToken cancellationToken)
    {
        var result = (await catalogService.GetServicesAsync(CurrentLaboratoryId, cancellationToken))
            .FirstOrDefault(item => item.Id == serviceId);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Creates a testing service for equipment owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPost]
    [ProducesResponseType<ServiceResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ServiceResponse>> CreateService(
        [FromBody] CreateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.CreateServiceAsync(
            CurrentLaboratoryId, request, cancellationToken);
        return CreatedAtAction(nameof(GetMyService), new { serviceId = result.Id }, result);
    }

    /// <summary>Updates a service owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPut("{serviceId:guid}")]
    [ProducesResponseType<ServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResponse>> UpdateService(
        Guid serviceId,
        [FromBody] UpdateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await catalogService.UpdateServiceAsync(
            CurrentLaboratoryId, serviceId, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Deletes a service owned by the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpDelete("{serviceId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteService(
        Guid serviceId,
        CancellationToken cancellationToken)
        => await catalogService.DeleteServiceAsync(
            CurrentLaboratoryId, serviceId, cancellationToken)
            ? NoContent()
            : NotFound();
}
