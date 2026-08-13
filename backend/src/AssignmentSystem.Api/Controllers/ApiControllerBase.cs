using System.Security.Claims;
using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AssignmentSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>The authenticated caller, rebuilt from the validated JWT claims.</summary>
    protected Caller CurrentCaller
    {
        get
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var roleClaim = User.FindFirstValue(ClaimTypes.Role);

            if (!Guid.TryParse(idClaim, out var userId) || !Enum.TryParse<UserRole>(roleClaim, out var role))
                throw new UnauthorizedException("The access token is missing required claims.");

            return new Caller(userId, role);
        }
    }
}
