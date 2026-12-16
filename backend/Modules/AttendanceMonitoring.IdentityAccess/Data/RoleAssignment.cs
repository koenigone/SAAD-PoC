namespace AttendanceMonitoring.IdentityAccess.Data
{
    // identity.role_assignments: set by an administrator (seeded in the poc)
    internal sealed class RoleAssignment
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Role Role { get; set; }
        public string? ScopeType { get; set; }
        public Guid? ScopeId { get; set; }
    }
}
