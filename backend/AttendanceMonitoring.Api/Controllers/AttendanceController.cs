using System.ComponentModel.DataAnnotations;
using AttendanceMonitoring.Attendance;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AttendanceMonitoring.Api.Controllers
{
    // FR02 register attendance and the tutor's code (figures 6a, 6b), thin: rules stay in AttendanceService
    [ApiController]
    [Route("attendance")]
    public sealed class AttendanceController : ControllerBase
    {
        public const string RegisterRateLimit = "register";

        private readonly IAttendanceService _attendance;
        private readonly TimeProvider _clock;

        public AttendanceController(IAttendanceService attendance, TimeProvider clock)
        {
            _attendance = attendance;
            _clock = clock;
        }

        // figure 6a: 200 with the open session, or 204 when there is nothing to register
        [HttpGet("open")]
        public async Task<ActionResult<OpenRegistration>> GetOpen(CancellationToken cancellationToken)
        {
            var open = await _attendance.GetOpenRegistration(User.GetUserId(), _clock.GetUtcNow().UtcDateTime, cancellationToken);
            return open == null ? NoContent() : open;
        }

        /* figure 6b, the rate limiter answers a sixth call in a minute with 429 before this runs (table 6)
         * -200 Recorded
         * -403 not this student's session
         * -409 NotInSession, SessionNotOpen or AlreadyRegistered
         * -422 CodeNotAccepted
         */
        [HttpPost]
        [EnableRateLimiting(RegisterRateLimit)]
        public async Task<ActionResult<RegistrationResult>> Register(RegisterRequest request, CancellationToken cancellationToken)
        {
            var result = await _attendance.RegisterWithCode(User.GetUserId(), request.SessionId, request.Code, cancellationToken);

            return result?.Outcome switch
            {
                null => Problem(statusCode: StatusCodes.Status403Forbidden, title: "You cannot register for this session."),
                RegistrationOutcome.Recorded => result,
                RegistrationOutcome.CodeNotAccepted => UnprocessableEntity(result),
                _ => Conflict(result)
            };
        }

        // next class for the nothing to register screen: 200, or 204 when there is none
        [HttpGet("/me/sessions/next")]
        public async Task<ActionResult<SessionWithModule>> GetNextSession(CancellationToken cancellationToken)
        {
            var result = await _attendance.GetNextSession(User.GetUserId(), _clock.GetUtcNow().UtcDateTime, cancellationToken);
            if (result == null) return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Only students have classes to register for.");

            return result.Next == null ? NoContent() : result.Next;
        }

        // the session in progress that the signed in tutor teaches: 200, or 204 when there is none
        [HttpGet("sessions/current")]
        public async Task<ActionResult<SessionWithModule>> GetCurrentSession(CancellationToken cancellationToken)
        {
            var current = await _attendance.GetCurrentTeachingSession(User.GetUserId(), _clock.GetUtcNow().UtcDateTime, cancellationToken);
            return current == null ? NoContent() : current;
        }

        // the tutor's code screen: the current code, seconds left and the live count
        [HttpGet("sessions/{sessionId:guid}/code")]
        public async Task<ActionResult<CodeDisplay>> GetCode(Guid sessionId, CancellationToken cancellationToken)
        {
            try
            {
                var display = await _attendance.GetCodeDisplay(User.GetUserId(), sessionId, cancellationToken);

                return display == null
                    ? Problem(statusCode: StatusCodes.Status403Forbidden, title: "You do not teach this session.")
                    : display;
            }
            catch (SessionNotPreparedException)
            {
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "This session has not been prepared yet. Is the Background Worker running?");
            }
        }

        public sealed record RegisterRequest(Guid SessionId, [Required] string Code);
    }
}
