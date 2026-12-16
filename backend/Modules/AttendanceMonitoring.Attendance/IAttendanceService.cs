namespace AttendanceMonitoring.Attendance
{
    // null Next means the student has no class coming up
    public sealed record NextSessionResult(SessionWithModule? Next);

    // attendance's entry point for the api (figure 5a), a null result means access denied (403)
    public interface IAttendanceService
    {
        Task<OpenRegistration?> GetOpenRegistration(Guid studentId, DateTime now, CancellationToken cancellationToken = default);

        Task<RegistrationResult?> RegisterWithCode(Guid studentId, Guid sessionId, string code, CancellationToken cancellationToken = default);

        // next class on the nothing to register screen (null result = denied, null Next = none)
        Task<NextSessionResult?> GetNextSession(Guid studentId, DateTime now, CancellationToken cancellationToken = default);

        // the session in progress that this tutor teaches, if any (the tutor's code screen)
        Task<SessionWithModule?> GetCurrentTeachingSession(Guid tutorId, DateTime now, CancellationToken cancellationToken = default);

        Task<CodeDisplay?> GetCodeDisplay(Guid tutorId, Guid sessionId, CancellationToken cancellationToken = default);
    }
}
