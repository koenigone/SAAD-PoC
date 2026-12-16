using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.IdentityAccess.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.IdentityAccess
{
    internal sealed class AccessPolicy : IAccessPolicy
    {
        private readonly IdentityAccessDbContext _db;
        private readonly IAcademicStructureQuery _academic;

        public AccessPolicy(IdentityAccessDbContext db, IAcademicStructureQuery academic)
        {
            _db = db;
            _academic = academic;
        }

        // a student, and enrolled on this session's module and group
        public async Task<bool> CanRegisterFor(Guid studentId, Guid sessionId, CancellationToken cancellationToken = default)
            => await HasRole(studentId, Role.Student, cancellationToken)
               && (await _academic.GetStudentsInSession(sessionId, cancellationToken)).Contains(studentId);

        // for a tutor, academic structure answers IsTeaching, it never calls back so there is no cycle
        public async Task<bool> CanDisplayCode(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
            => await HasRole(userId, Role.Tutor, cancellationToken)
               && await _academic.IsTeaching(userId, sessionId, cancellationToken);

        // a student viewing their own attendance only
        public async Task<bool> CanViewAttendanceOf(Guid userId, Guid studentId, CancellationToken cancellationToken = default)
            => userId == studentId && await HasRole(userId, Role.Student, cancellationToken);

        // several roles combine: each question only needs one matching assignment
        private Task<bool> HasRole(Guid userId, Role role, CancellationToken cancellationToken)
            => _db.RoleAssignments.AnyAsync(a => a.UserId == userId && a.Role == role, cancellationToken);
    }
}
