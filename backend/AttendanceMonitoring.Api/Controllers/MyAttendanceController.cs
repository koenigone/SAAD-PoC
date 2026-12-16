using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.AnalyticsReporting;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceMonitoring.Api.Controllers
{
    // FR03: a student views their own attendance for one module (figure 7), thin controller
    [ApiController]
    public sealed class MyAttendanceController : ControllerBase
    {
        private readonly IAttendanceAnalytics _analytics;

        public MyAttendanceController(IAttendanceAnalytics analytics)
        {
            _analytics = analytics;
        }

        // the modules for the module select on my attendance (own enrolments only)
        [HttpGet("me/modules")]
        public async Task<ActionResult<IReadOnlyList<ModuleInfo>>> GetMyModules(CancellationToken cancellationToken)
        {
            Guid userId = User.GetUserId();
            var modules = await _analytics.GetStudentModules(userId, userId, cancellationToken);

            return modules == null
                ? Problem(statusCode: StatusCodes.Status403Forbidden, title: "Only students have modules to view.")
                : Ok(modules);
        }

        [HttpGet("me/modules/{moduleOccurrenceId:guid}/attendance")]
        public async Task<ActionResult<ModuleAttendanceView>> GetModuleAttendance(Guid moduleOccurrenceId, CancellationToken cancellationToken)
        {
            // studentId comes from the token, not the url, so a student can only ask for their own record
            Guid userId = User.GetUserId();
            var view = await _analytics.GetModuleAttendance(userId, userId, moduleOccurrenceId, cancellationToken);

            return view == null
                ? Problem(statusCode: StatusCodes.Status403Forbidden, title: "You cannot view this attendance.")
                : view;
        }
    }
}
