using System.ComponentModel.DataAnnotations;
using AttendanceMonitoring.Attendance;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AttendanceMonitoring.Api.Controllers;

/// <summary>FR02 register attendance and the tutor's code (Figures 6a, 6b). Thin: rules stay in AttendanceService.</summary>
[ApiController]
[Route("attendance")]
public sealed class AttendanceController(IAttendanceService attendance, TimeProvider clock) : ControllerBase
{
    public const string RegisterRateLimit = "register";

    /// <summary>Figure 6a: 200 with the open session, or 204 when there is nothing to register.</summary>
    [HttpGet("open")]
    public async Task<ActionResult<OpenRegistration>> GetOpen(CancellationToken cancellationToken)
    {
        var open = await attendance.GetOpenRegistration(User.GetUserId(), clock.GetUtcNow().UtcDateTime, cancellationToken);
        return open is null ? NoContent() : open;
    }

    /// <summary>
    /// Figure 6b. The rate limiter answers a sixth call in a minute with 429 before this runs (Table 6).
    /// 200 Recorded, 403 not this student's session, 409 NotInSession/SessionNotOpen/AlreadyRegistered, 422 CodeNotAccepted.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(RegisterRateLimit)]
    public async Task<ActionResult<RegistrationResult>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await attendance.RegisterWithCode(User.GetUserId(), request.SessionId, request.Code, cancellationToken);
        return result?.Outcome switch
        {
            null => Problem(statusCode: StatusCodes.Status403Forbidden, title: "You cannot register for this session."),
            RegistrationOutcome.Recorded => result,
            RegistrationOutcome.CodeNotAccepted => UnprocessableEntity(result),
            _ => Conflict(result),
        };
    }

    /// <summary>"Next class" for the Nothing to register screen: 200, or 204 when there is none.</summary>
    [HttpGet("/me/sessions/next")]
    public async Task<ActionResult<SessionWithModule>> GetNextSession(CancellationToken cancellationToken)
    {
        var result = await attendance.GetNextSession(User.GetUserId(), clock.GetUtcNow().UtcDateTime, cancellationToken);
        if (result is null)
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Only students have classes to register for.");
        }
        return result.Next is null ? NoContent() : result.Next;
    }

    /// <summary>The session in progress that the signed-in tutor teaches: 200, or 204 when there is none.</summary>
    [HttpGet("sessions/current")]
    public async Task<ActionResult<SessionWithModule>> GetCurrentSession(CancellationToken cancellationToken)
    {
        var current = await attendance.GetCurrentTeachingSession(User.GetUserId(), clock.GetUtcNow().UtcDateTime, cancellationToken);
        return current is null ? NoContent() : current;
    }

    /// <summary>The tutor's code screen: the current code, seconds left and the live count.</summary>
    [HttpGet("sessions/{sessionId:guid}/code")]
    public async Task<ActionResult<CodeDisplay>> GetCode(Guid sessionId, CancellationToken cancellationToken)
    {
        try
        {
            var display = await attendance.GetCodeDisplay(User.GetUserId(), sessionId, cancellationToken);
            return display is null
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
