using AttendanceMonitoring.IdentityAccess;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceMonitoring.Api.Controllers;

/// <summary>Who is signed in and which roles they have (for the basic front end).</summary>
[ApiController]
public sealed class MeController(IUserProfileQuery profiles) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<UserProfile>> GetMe(CancellationToken cancellationToken)
    {
        var profile = await profiles.GetProfile(User.GetUserId(), cancellationToken);
        return profile is null
            ? Problem(statusCode: StatusCodes.Status403Forbidden, title: "This account is not known to the attendance system.")
            : profile;
    }
}
