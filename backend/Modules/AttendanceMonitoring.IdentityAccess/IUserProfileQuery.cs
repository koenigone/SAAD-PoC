namespace AttendanceMonitoring.IdentityAccess;

/// <summary>Who is signed in, for the "signed in as" line. Names stay in the identity schema (Table 6).</summary>
public interface IUserProfileQuery
{
    Task<UserProfile?> GetProfile(Guid userId, CancellationToken cancellationToken = default);
}

public sealed record UserProfile(Guid Id, string UniversityId, string DisplayName, IReadOnlyList<Role> Roles);
