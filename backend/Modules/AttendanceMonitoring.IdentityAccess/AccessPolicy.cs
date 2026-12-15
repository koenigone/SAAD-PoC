namespace AttendanceMonitoring.IdentityAccess;

internal sealed class AccessPolicy : IAccessPolicy
{
    // FR03: a student may view their own attendance. Staff rules (tutor, adviser, leaders) are added
    // with sign-in; until then everyone else is denied by default.
    public Task<bool> CanViewAttendanceOf(Guid userId, Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult(userId == studentId);
}
