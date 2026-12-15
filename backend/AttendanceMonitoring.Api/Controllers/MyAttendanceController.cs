using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.AnalyticsReporting;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceMonitoring.Api.Controllers;

/// <summary>FR03: a student views their own attendance for one module (Figure 7). Thin controller.</summary>
[ApiController]
public sealed class MyAttendanceController(IAttendanceAnalytics analytics) : ControllerBase
{
    /// <summary>The modules for the module select on My attendance (own enrolments only).</summary>
    [HttpGet("me/modules")]
    public async Task<ActionResult<IReadOnlyList<ModuleInfo>>> GetMyModules(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var modules = await analytics.GetStudentModules(userId, userId, cancellationToken);
        return modules is null
            ? Problem(statusCode: StatusCodes.Status403Forbidden, title: "Only students have modules to view.")
            : Ok(modules);
    }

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
