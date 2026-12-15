namespace AttendanceMonitoring.Attendance;

/// <summary>Attendance's entry point for the API (Figure 5a). A null result means access denied (403).</summary>
public interface IAttendanceService
{
    Task<OpenRegistration?> GetOpenRegistration(Guid studentId, DateTime now, CancellationToken cancellationToken = default);

    Task<RegistrationResult?> RegisterWithCode(Guid studentId, Guid sessionId, string code, CancellationToken cancellationToken = default);

    Task<CodeDisplay?> GetCodeDisplay(Guid tutorId, Guid sessionId, CancellationToken cancellationToken = default);
}
