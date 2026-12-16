using AttendanceMonitoring.IdentityAccess;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceMonitoring.Api.Controllers
{
    // who is signed in and which roles they have (for the basic front end)
    [ApiController]
    public sealed class MeController : ControllerBase
    {
        private readonly IUserProfileQuery _profiles;

        public MeController(IUserProfileQuery profiles)
        {
            _profiles = profiles;
        }

        [HttpGet("me")]
        public async Task<ActionResult<UserProfile>> GetMe(CancellationToken cancellationToken)
        {
            var profile = await _profiles.GetProfile(User.GetUserId(), cancellationToken);

            return profile == null
                ? Problem(statusCode: StatusCodes.Status403Forbidden, title: "This account is not known to the attendance system.")
                : profile;
        }
    }
}
