using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Route("api/registrations")]
public sealed class RegistrationController(
    IRegistrationApiService registrationService,
    IUploadStorage uploadStorage) : ApiControllerBase
{
    /// <summary>Submits a requester or provider laboratory registration with its licence document.</summary>
    [AllowAnonymous]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RegistrationResponse>> Register(
        [FromForm] RegisterLaboratoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await registrationService.RegisterAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetStatus), new { registrationId = result.Id }, result);
    }

    /// <summary>Gets the review status of a submitted registration.</summary>
    [AllowAnonymous]
    [HttpGet("{registrationId:guid}")]
    [ProducesResponseType<RegistrationStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrationStatusResponse>> GetStatus(
        Guid registrationId,
        CancellationToken cancellationToken)
    {
        var result = await registrationService.GetStatusAsync(registrationId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Lists licence-document metadata for administrator review.</summary>
    [Authorize(Roles = "ADMIN")]
    [HttpGet("{registrationId:guid}/documents")]
    [ProducesResponseType<IReadOnlyList<RegistrationDocumentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegistrationDocumentResponse>>> GetDocuments(
        Guid registrationId,
        CancellationToken cancellationToken)
        => Ok(await registrationService.GetDocumentsAsync(registrationId, cancellationToken));

    /// <summary>Lists registration-document metadata for the authenticated laboratory.</summary>
    [Authorize(Roles = "REQUESTER,PROVIDER")]
    [HttpGet("mine/documents")]
    [ProducesResponseType<IReadOnlyList<RegistrationDocumentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegistrationDocumentResponse>>> GetMyDocuments(
        CancellationToken cancellationToken)
        => Ok(await registrationService.GetMyDocumentsAsync(CurrentLaboratoryId, cancellationToken));

    /// <summary>Downloads a registration document belonging to the authenticated laboratory.</summary>
    [Authorize(Roles = "REQUESTER,PROVIDER")]
    [HttpGet("mine/documents/{documentId:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadMyDocument(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await registrationService.GetMyDocumentAsync(
            CurrentLaboratoryId, documentId, cancellationToken);
        if (document is null)
            return NotFound();

        return File(uploadStorage.OpenRead(document.StorageKey), document.ContentType, document.OriginalFilename);
    }

    /// <summary>Downloads a licence document for administrator review.</summary>
    [Authorize(Roles = "ADMIN")]
    [HttpGet("documents/{documentId:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadDocument(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await registrationService.GetDocumentAsync(documentId, cancellationToken);
        if (document is null)
            return NotFound();

        var stream = uploadStorage.OpenRead(document.StorageKey);
        return File(stream, document.ContentType, document.OriginalFilename);
    }
}
