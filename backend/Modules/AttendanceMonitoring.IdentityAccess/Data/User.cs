namespace AttendanceMonitoring.IdentityAccess.Data
{
    // identity.users: filled from the university identity provider at sign in
    internal sealed class User
    {
        public Guid Id { get; set; }
        public string UniversityId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
