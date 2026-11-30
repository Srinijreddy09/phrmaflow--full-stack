using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Route("api/ratings")]
public sealed class RatingsController(IRatingApiService ratingService) : ApiControllerBase
{
    /// <summary>Lists ratings, optionally limited to a laboratory's bookings.</summary>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RatingResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RatingResponse>>> GetRatings(
        [FromQuery] Guid? laboratoryId,
        [FromQuery] Guid? serviceId,
        CancellationToken cancellationToken)
        => Ok(await ratingService.GetRatingsAsync(laboratoryId, serviceId, cancellationToken));

    /// <summary>Gets a rating by identifier.</summary>
    [AllowAnonymous]
    [HttpGet("{ratingId:guid}")]
    [ProducesResponseType<RatingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RatingResponse>> GetRating(
        Guid ratingId,
        CancellationToken cancellationToken)
    {
        var result = await ratingService.GetRatingAsync(ratingId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Submits a rating for a completed booking owned by the requester.</summary>
    [Authorize(Roles = "REQUESTER")]
    [HttpPost]
    [ProducesResponseType<RatingResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RatingResponse>> CreateRating(
        [FromBody] CreateRatingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await ratingService.CreateRatingAsync(
            CurrentLaboratoryId, request, cancellationToken);
        return CreatedAtAction(nameof(GetRating), new { ratingId = result.Id }, result);
    }
}
