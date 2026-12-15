namespace AttendanceMonitoring.IdentityAccess;

/// <summary>
/// Answers every "can this user..." question from role and scope (ADR05, Figure 5b, Table 7).
/// Anything not allowed here is denied by default.
/// </summary>
public interface IAccessPolicy
{
    /// <summary>Student registering for a session of a module they are enrolled on.</summary>
    Task<bool> CanRegisterFor(Guid studentId, Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Tutor showing the code for a session they teach.</summary>
    Task<bool> CanDisplayCode(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>In the PoC, a student viewing their own attendance. Staff views are design only.</summary>
    Task<bool> CanViewAttendanceOf(Guid userId, Guid studentId, CancellationToken cancellationToken = default);
}
