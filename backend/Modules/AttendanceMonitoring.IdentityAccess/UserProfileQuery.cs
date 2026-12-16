using AttendanceMonitoring.IdentityAccess.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.IdentityAccess
{
    internal sealed class UserProfileQuery : IUserProfileQuery
    {
        private readonly IdentityAccessDbContext _db;

        public UserProfileQuery(IdentityAccessDbContext db)
        {
            _db = db;
        }

        // the signed in user's name, university id and roles
        public async Task<UserProfile?> GetProfile(Guid userId, CancellationToken cancellationToken = default)
        {
            var user = await _db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user == null) return null; // not known to the attendance system

            var roles = await _db.RoleAssignments.AsNoTracking()
                .Where(a => a.UserId == userId).Select(a => a.Role).Distinct().ToListAsync(cancellationToken);

            return new UserProfile(user.Id, user.UniversityId, user.DisplayName, roles);
        }
    }
}
