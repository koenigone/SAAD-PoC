namespace AttendanceMonitoring.IdentityAccess;

/// <summary>Answers every "can this user..." question (ADR05, Figure 5b). Anything not allowed here is denied.</summary>
public interface IAccessPolicy
{
    Task<bool> CanViewAttendanceOf(Guid userId, Guid studentId, CancellationToken cancellationToken = default);
}
