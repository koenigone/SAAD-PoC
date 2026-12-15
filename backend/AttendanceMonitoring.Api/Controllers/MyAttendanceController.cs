using AttendanceMonitoring.AnalyticsReporting;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceMonitoring.Api.Controllers;

/// <summary>FR03: a student views their own attendance for one module (Figure 7). Thin controller.</summary>
[ApiController]
public sealed class MyAttendanceController(IAttendanceAnalytics analytics) : ControllerBase
{
    [HttpGet("me/modules/{moduleOccurrenceId:guid}/attendance")]
    public async Task<ActionResult<ModuleAttendanceView>> GetModuleAttendance(Guid moduleOccurrenceId, CancellationToken cancellationToken)
    {
        // studentId comes from the token, not the URL, so a student can only ask for their own record.
        var userId = User.GetUserId();
        var view = await analytics.GetModuleAttendance(userId, userId, moduleOccurrenceId, cancellationToken);
        return view is null
            ? Problem(statusCode: StatusCodes.Status403Forbidden, title: "You cannot view this attendance.")
            : view;
    }
}
