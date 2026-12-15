using AttendanceMonitoring.AnalyticsReporting;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceMonitoring.Api.Controllers;

/// <summary>FR03: a student views their own attendance for one module (Figure 5b).</summary>
[ApiController]
[Route("api/my-attendance")]
public sealed class MyAttendanceController(IAttendanceAnalytics analytics, IConfiguration configuration) : ControllerBase
{
    [HttpGet("{moduleOccurrenceId:guid}")]
    public async Task<ActionResult<ModuleAttendanceView>> GetModuleAttendance(Guid moduleOccurrenceId, CancellationToken cancellationToken)
    {
        // TEMPORARY until sign-in (Keycloak) is added: the signed-in user is a seeded test student
        // set in appsettings.Development.json. It will come from the token's user ID instead.
        if (!Guid.TryParse(configuration["DevelopmentSignIn:UserId"], out var userId))
        {
            return Unauthorized();
        }

        var view = await analytics.GetModuleAttendance(userId, userId, moduleOccurrenceId, cancellationToken);
        return view is null ? StatusCode(StatusCodes.Status403Forbidden) : view;
    }
}
