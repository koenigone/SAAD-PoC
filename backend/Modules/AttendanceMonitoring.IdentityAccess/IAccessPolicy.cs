namespace AttendanceMonitoring.IdentityAccess
{
    /// <summary>
    /// answers every "can this user..." question from role and scope (ADR05, figure 5b, table 7)
    ///
    /// anything not allowed here is denied by default
    /// </summary>
    public interface IAccessPolicy
    {
        // student registering for a session of a module they are enrolled on
        Task<bool> CanRegisterFor(Guid studentId, Guid sessionId, CancellationToken cancellationToken = default);

        // tutor showing the code for a session they teach
        Task<bool> CanDisplayCode(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);

        // in the poc, a student viewing their own attendance (staff views are design only)
        Task<bool> CanViewAttendanceOf(Guid userId, Guid studentId, CancellationToken cancellationToken = default);
    }
}
