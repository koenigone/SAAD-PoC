namespace AttendanceMonitoring.IdentityAccess.Data;

/// <summary>identity.role_assignments: set by an Administrator (seeded in the PoC).</summary>
internal sealed class RoleAssignment
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Role Role { get; set; }
    public string? ScopeType { get; set; }
    public Guid? ScopeId { get; set; }
}
