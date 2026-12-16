namespace AttendanceMonitoring.IdentityAccess
{
    // who is signed in, for the "signed in as" line, names stay in the identity schema (table 6)
    public interface IUserProfileQuery
    {
        Task<UserProfile?> GetProfile(Guid userId, CancellationToken cancellationToken = default);
    }

    public sealed record UserProfile(Guid Id, string UniversityId, string DisplayName, IReadOnlyList<Role> Roles);
}
