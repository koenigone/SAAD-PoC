namespace AttendanceMonitoring.IdentityAccess.Data;

/// <summary>identity.users: filled from the University Identity Provider at sign-in.</summary>
internal sealed class User
{
    public Guid Id { get; set; }
    public string UniversityId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
}
