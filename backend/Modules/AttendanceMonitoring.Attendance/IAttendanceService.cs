namespace AttendanceMonitoring.Attendance;

public sealed record NextSessionResult(SessionWithModule? Next);

/// <summary>Attendance's entry point for the API (Figure 5a). A null result means access denied (403).</summary>
public interface IAttendanceService
{
    Task<OpenRegistration?> GetOpenRegistration(Guid studentId, DateTime now, CancellationToken cancellationToken = default);

    Task<RegistrationResult?> RegisterWithCode(Guid studentId, Guid sessionId, string code, CancellationToken cancellationToken = default);

    /// <summary>"Next class" on the Nothing to register screen. Null result = denied; null Session = none.</summary>
    Task<NextSessionResult?> GetNextSession(Guid studentId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>The session in progress that this tutor teaches, if any (the tutor's code screen).</summary>
    Task<SessionWithModule?> GetCurrentTeachingSession(Guid tutorId, DateTime now, CancellationToken cancellationToken = default);

    Task<CodeDisplay?> GetCodeDisplay(Guid tutorId, Guid sessionId, CancellationToken cancellationToken = default);
}
