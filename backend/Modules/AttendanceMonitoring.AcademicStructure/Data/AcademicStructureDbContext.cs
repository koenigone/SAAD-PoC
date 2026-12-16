using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.AcademicStructure.Data
{
    internal sealed class AcademicStructureDbContext : DbContext
    {
        public const string Schema = "academic";

        public DbSet<ModuleOccurrence> ModuleOccurrences => Set<ModuleOccurrence>();
        public DbSet<Enrolment> Enrolments => Set<Enrolment>();
        public DbSet<Session> Sessions => Set<Session>();
        public DbSet<TeachingAllocation> TeachingAllocations => Set<TeachingAllocation>();

        public AcademicStructureDbContext(DbContextOptions<AcademicStructureDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema(Schema);

            // MODULE OCCURRENCES
            modelBuilder.Entity<ModuleOccurrence>(occurrence =>
            {
                occurrence.ToTable("module_occurrences");
                occurrence.HasKey(o => o.Id);
                occurrence.Property(o => o.Id).HasColumnName("id");
                occurrence.Property(o => o.ModuleCode).HasColumnName("module_code").HasMaxLength(10);
                occurrence.Property(o => o.Title).HasColumnName("title").HasMaxLength(120);
                occurrence.Property(o => o.AcademicYear).HasColumnName("academic_year").HasColumnType("char(7)");
                occurrence.Property(o => o.Semester).HasColumnName("semester");
                occurrence.HasIndex(o => new { o.ModuleCode, o.AcademicYear, o.Semester }).IsUnique();
            });

            // ENROLMENTS
            modelBuilder.Entity<Enrolment>(enrolment =>
            {
                enrolment.ToTable("enrolments");
                enrolment.HasKey(e => new { e.ModuleOccurrenceId, e.StudentId });
                enrolment.Property(e => e.ModuleOccurrenceId).HasColumnName("module_occurrence_id");
                enrolment.Property(e => e.StudentId).HasColumnName("student_id"); // REF identity.users, not enforced
                enrolment.Property(e => e.TeachingGroup).HasColumnName("teaching_group").HasMaxLength(20);
                enrolment.HasOne<ModuleOccurrence>().WithMany().HasForeignKey(e => e.ModuleOccurrenceId).OnDelete(DeleteBehavior.Restrict);
            });

            // SESSIONS
            modelBuilder.Entity<Session>(session =>
            {
                session.ToTable("sessions", table =>
                    table.HasCheckConstraint("ck_sessions_ends_after_starts", "ends_at > starts_at"));
                session.HasKey(s => s.Id);
                session.Property(s => s.Id).HasColumnName("id");
                session.Property(s => s.ModuleOccurrenceId).HasColumnName("module_occurrence_id");
                session.Property(s => s.Type).HasColumnName("type").HasMaxLength(10);
                session.Property(s => s.GroupName).HasColumnName("group_name").HasMaxLength(20);
                session.Property(s => s.TeachingWeek).HasColumnName("teaching_week");
                session.Property(s => s.StartsAt).HasColumnName("starts_at"); // timestamptz (UTC)
                session.Property(s => s.EndsAt).HasColumnName("ends_at");     // timestamptz (UTC)
                session.Property(s => s.Room).HasColumnName("room").HasMaxLength(20);
                session.HasOne<ModuleOccurrence>().WithMany().HasForeignKey(s => s.ModuleOccurrenceId).OnDelete(DeleteBehavior.Restrict);
                session.HasIndex(s => new { s.ModuleOccurrenceId, s.StartsAt });
                session.HasIndex(s => s.StartsAt);
                session.HasIndex(s => s.EndsAt);
            });

            // TEACHING ALLOCATIONS
            modelBuilder.Entity<TeachingAllocation>(allocation =>
            {
                allocation.ToTable("teaching_allocations");
                allocation.HasKey(a => new { a.SessionId, a.StaffId });
                allocation.Property(a => a.SessionId).HasColumnName("session_id");
                allocation.Property(a => a.StaffId).HasColumnName("staff_id"); // REF identity.users, not enforced
                allocation.HasOne<Session>().WithMany().HasForeignKey(a => a.SessionId).OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
