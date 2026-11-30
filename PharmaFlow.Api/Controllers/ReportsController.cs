using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Authorize(Roles = "REQUESTER,PROVIDER")]
[Route("api/reports")]
public sealed class ReportsController(
    IReportApiService reportService,
    IUploadStorage uploadStorage) : ApiControllerBase
{
    /// <summary>Lists final reports available to the authenticated requester.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<ReportResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReportResponse>>> GetMyReports(
        CancellationToken cancellationToken)
        => Ok(await reportService.GetRequesterReportsAsync(CurrentLaboratoryId, cancellationToken));

    /// <summary>Lists reports uploaded by or available to the authenticated provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpGet("provider")]
    [ProducesResponseType<IReadOnlyList<ReportResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReportResponse>>> GetProviderReports(
        CancellationToken cancellationToken)
        => Ok(await reportService.GetProviderReportsAsync(CurrentLaboratoryId, cancellationToken));

    /// <summary>Gets report metadata when the authenticated laboratory is a booking participant.</summary>
    [HttpGet("{reportId:guid}")]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportResponse>> GetReport(
        Guid reportId,
        CancellationToken cancellationToken)
    {
        var result = await reportService.GetReportAsync(
            reportId,
            CurrentLaboratoryId,
            provider: User.IsInRole("PROVIDER"),
            cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Uploads the final report for a completed booking owned by the provider.</summary>
    [Authorize(Roles = "PROVIDER")]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ReportResponse>> UploadReport(
        [FromForm] CreateReportRequest request,
        CancellationToken cancellationToken)
    {
        var result = await reportService.UploadReportAsync(
            CurrentLaboratoryId, CurrentUserId, request, cancellationToken);
        return CreatedAtAction(nameof(GetReport), new { reportId = result.Id }, result);
    }

    /// <summary>Downloads a report available to the authenticated booking participant.</summary>
    [HttpGet("{reportId:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadReport(
        Guid reportId,
        CancellationToken cancellationToken)
    {
        var document = await reportService.GetReportFileAsync(
            reportId,
            CurrentLaboratoryId,
            provider: User.IsInRole("PROVIDER"),
            cancellationToken);
        if (document is null)
            return NotFound();

        var stream = uploadStorage.OpenRead(document.StorageKey);
        return File(stream, document.ContentType, document.OriginalFilename);
    }
}
