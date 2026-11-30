using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Authorize(Roles = "ADMIN")]
[Route("api/admin")]
public sealed class AdminController(IAdminApiService adminService) : ApiControllerBase
{
    /// <summary>Lists registrations awaiting administrator review.</summary>
    [HttpGet("verifications/pending")]
    [ProducesResponseType<IReadOnlyList<PendingRegistrationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PendingRegistrationResponse>>> GetPending(
        CancellationToken cancellationToken)
        => Ok(await adminService.GetPendingRegistrationsAsync(cancellationToken));

    /// <summary>Lists all registration submissions for administrator review.</summary>
    [HttpGet("registrations")]
    [ProducesResponseType<IReadOnlyList<AdminRegistrationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminRegistrationResponse>>> GetRegistrations(
        CancellationToken cancellationToken)
        => Ok(await adminService.GetRegistrationsAsync(cancellationToken));

    /// <summary>Lists approved laboratories and their current account status.</summary>
    [HttpGet("laboratories")]
    [ProducesResponseType<IReadOnlyList<AdminLaboratoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminLaboratoryResponse>>> GetLaboratories(
        CancellationToken cancellationToken)
        => Ok(await adminService.GetLaboratoriesAsync(cancellationToken));

    /// <summary>Gets an approved laboratory and account details.</summary>
    [HttpGet("laboratories/{laboratoryId:guid}")]
    [ProducesResponseType<AdminLaboratoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminLaboratoryResponse>> GetLaboratory(
        Guid laboratoryId,
        CancellationToken cancellationToken)
    {
        var result = await adminService.GetLaboratoryAsync(laboratoryId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Gets full registration and laboratory details for administrator review.</summary>
    [HttpGet("registrations/{registrationId:guid}")]
    [ProducesResponseType<AdminRegistrationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminRegistrationResponse>> GetRegistration(
        Guid registrationId,
        CancellationToken cancellationToken)
    {
        var result = await adminService.GetRegistrationAsync(registrationId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Returns platform counts for the administrator overview.</summary>
    [HttpGet("overview")]
    [ProducesResponseType<AdminOverviewResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminOverviewResponse>> GetOverview(CancellationToken cancellationToken)
        => Ok(await adminService.GetOverviewAsync(cancellationToken));

    /// <summary>Approves a pending laboratory registration.</summary>
    [HttpPost("registrations/{registrationId:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(
        Guid registrationId,
        [FromBody] RegistrationDecisionRequest request,
        CancellationToken cancellationToken)
    {
        await adminService.DecideRegistrationAsync(
            registrationId, CurrentUserId, approve: true, request.Remark, cancellationToken);
        return NoContent();
    }

    /// <summary>Rejects a pending laboratory registration.</summary>
    [HttpPost("registrations/{registrationId:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(
        Guid registrationId,
        [FromBody] RegistrationDecisionRequest request,
        CancellationToken cancellationToken)
    {
        await adminService.DecideRegistrationAsync(
            registrationId, CurrentUserId, approve: false, request.Remark, cancellationToken);
        return NoContent();
    }

    /// <summary>Activates or deactivates an approved laboratory account.</summary>
    [HttpPut("laboratories/{laboratoryId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetLaboratoryStatus(
        Guid laboratoryId,
        [FromBody] SetLaboratoryStatusRequest request,
        CancellationToken cancellationToken)
    {
        await adminService.SetLaboratoryStatusAsync(
            laboratoryId, CurrentUserId, request.Status, request.Reason, cancellationToken);
        return NoContent();
    }
}
