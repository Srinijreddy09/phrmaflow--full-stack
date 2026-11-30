using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Services;

namespace PharmaFlow.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(
    IAuthApiService authService,
    IWebHostEnvironment environment) : ApiControllerBase
{
    /// <summary>Authenticates a user and returns a JWT bearer token.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        return result is null ? Unauthorized() : Ok(result);
    }

    /// <summary>Starts a password reset; Development returns a one-time token in the response.</summary>
    [AllowAnonymous]
    [HttpPost("password-reset")]
    [ProducesResponseType<PasswordResetResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PasswordResetResponse>> RequestPasswordReset(
        [FromBody] PasswordResetRequest request,
        CancellationToken cancellationToken)
        => Ok(await authService.RequestPasswordResetAsync(
            request.Email,
            environment.IsDevelopment(),
            cancellationToken));

    /// <summary>Consumes a one-time reset token and changes the password.</summary>
    [AllowAnonymous]
    [HttpPost("password-reset/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompletePasswordReset(
        [FromBody] CompletePasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        if (!await authService.CompletePasswordResetAsync(request, cancellationToken))
            return Problem(
                title: "Invalid reset token",
                detail: "The token is invalid, expired, or already used.",
                statusCode: StatusCodes.Status400BadRequest);
        return NoContent();
    }

    /// <summary>Returns the current user's public profile.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var result = await authService.GetCurrentUserAsync(CurrentUserId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Updates the current user's display name.</summary>
    [Authorize]
    [HttpPut("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> UpdateCurrentUser(
        [FromBody] UpdateUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.UpdateCurrentUserAsync(CurrentUserId, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Changes the current user's password after verifying the existing password.</summary>
    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ChangePasswordAsync(CurrentUserId, request, cancellationToken);
        return NoContent();
    }
}
