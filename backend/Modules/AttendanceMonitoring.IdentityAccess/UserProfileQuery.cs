using AttendanceMonitoring.IdentityAccess.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.IdentityAccess;

internal sealed class UserProfileQuery(IdentityAccessDbContext db) : IUserProfileQuery
{
    public async Task<UserProfile?> GetProfile(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roles = await db.RoleAssignments.AsNoTracking()
            .Where(a => a.UserId == userId).Select(a => a.Role).Distinct().ToListAsync(cancellationToken);
        return new UserProfile(user.Id, user.UniversityId, user.DisplayName, roles);
    }
}
