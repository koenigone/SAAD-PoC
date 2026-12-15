using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.IdentityAccess.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.IdentityAccess;

internal sealed class AccessPolicy(IdentityAccessDbContext db, IAcademicStructureQuery academic) : IAccessPolicy
{
    public async Task<bool> CanRegisterFor(Guid studentId, Guid sessionId, CancellationToken cancellationToken = default) =>
        await HasRole(studentId, Role.Student, cancellationToken)
        && (await academic.GetStudentsInSession(sessionId, cancellationToken)).Contains(studentId);

    // For a tutor, Academic Structure answers IsTeaching; it never calls back, so there is no cycle.
    public async Task<bool> CanDisplayCode(Guid userId, Guid sessionId, CancellationToken cancellationToken = default) =>
        await HasRole(userId, Role.Tutor, cancellationToken)
        && await academic.IsTeaching(userId, sessionId, cancellationToken);

    public async Task<bool> CanViewAttendanceOf(Guid userId, Guid studentId, CancellationToken cancellationToken = default) =>
        userId == studentId && await HasRole(userId, Role.Student, cancellationToken);

    // Several roles combine: each question only needs one matching assignment.
    private Task<bool> HasRole(Guid userId, Role role, CancellationToken cancellationToken) =>
        db.RoleAssignments.AnyAsync(a => a.UserId == userId && a.Role == role, cancellationToken);
}
