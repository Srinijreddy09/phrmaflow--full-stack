using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace PharmaFlow.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid CurrentUserId
    {
        get
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return Guid.TryParse(value, out var userId)
                ? userId
                : throw new UnauthorizedAccessException("The authenticated token has no user identifier.");
        }
    }

    protected Guid CurrentLaboratoryId
    {
        get
        {
            var value = User.FindFirstValue("laboratory_id");
            return Guid.TryParse(value, out var laboratoryId)
                ? laboratoryId
                : throw new UnauthorizedAccessException("The authenticated account is not linked to a laboratory.");
        }
    }
}
