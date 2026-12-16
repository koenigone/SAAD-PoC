using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.IdentityAccess.Data
{
    internal sealed class IdentityAccessDbContext : DbContext
    {
        public const string Schema = "identity";

        public DbSet<User> Users => Set<User>();
        public DbSet<RoleAssignment> RoleAssignments => Set<RoleAssignment>();

        public IdentityAccessDbContext(DbContextOptions<IdentityAccessDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema(Schema);

            // USERS
            modelBuilder.Entity<User>(user =>
            {
                user.ToTable("users");
                user.HasKey(u => u.Id);
                user.Property(u => u.Id).HasColumnName("id");
                user.Property(u => u.UniversityId).HasColumnName("university_id").HasMaxLength(20);
                user.Property(u => u.DisplayName).HasColumnName("display_name").HasMaxLength(100);
                user.Property(u => u.Email).HasColumnName("email").HasMaxLength(254);
                user.HasIndex(u => u.UniversityId).IsUnique();
                user.HasIndex(u => u.Email).IsUnique();
            });

            // ROLE ASSIGNMENTS
            modelBuilder.Entity<RoleAssignment>(assignment =>
            {
                assignment.ToTable("role_assignments", table => table.HasCheckConstraint(
                    "ck_role_assignments_role",
                    $"role IN ({string.Join(", ", Enum.GetNames<Role>().Select(r => $"'{r}'"))})"));
                assignment.HasKey(a => a.Id);
                assignment.Property(a => a.Id).HasColumnName("id");
                assignment.Property(a => a.UserId).HasColumnName("user_id");
                assignment.Property(a => a.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20);
                assignment.Property(a => a.ScopeType).HasColumnName("scope_type").HasMaxLength(20);
                assignment.Property(a => a.ScopeId).HasColumnName("scope_id");

                // same schema foreign key (figure 9): one user has zero or many role assignments
                assignment.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Restrict);

                // UNIQUE NULLS NOT DISTINCT (user_id, role, scope_id): a role without a scope is stored once
                assignment.HasIndex(a => new { a.UserId, a.Role, a.ScopeId }).IsUnique().AreNullsDistinct(false);
            });
        }
    }
}
