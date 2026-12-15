using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.Attendance.Data;

internal sealed class AttendanceDbContext(DbContextOptions<AttendanceDbContext> options) : DbContext(options)
{
    public const string Schema = "attendance";

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<SessionCode> SessionCodes => Set<SessionCode>();
    public DbSet<LearningContractExtension> LearningContractExtensions => Set<LearningContractExtension>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<AttendanceRecord>(record =>
        {
            record.ToTable("attendance_records", table => table.HasCheckConstraint(
                "ck_attendance_records_status",
                $"status IN ({string.Join(", ", Enum.GetNames<AttendanceStatus>().Select(s => $"'{s}'"))})"));
            record.HasKey(r => r.Id);
            record.Property(r => r.Id).HasColumnName("id");
            record.Property(r => r.StudentId).HasColumnName("student_id"); // REF identity.users, not enforced
            record.Property(r => r.SessionId).HasColumnName("session_id"); // REF academic.sessions, not enforced
            record.Property(r => r.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20)
                .HasDefaultValue(AttendanceStatus.NotRecorded).HasSentinel((AttendanceStatus)(-1));
            record.Property(r => r.RecordedAt).HasColumnName("recorded_at"); // timestamptz null
            record.HasIndex(r => new { r.StudentId, r.SessionId }).IsUnique(); // one entry per student per session
            record.HasIndex(r => r.SessionId); // tutor's live count
        });

        modelBuilder.Entity<SessionCode>(code =>
        {
            code.ToTable("session_codes");
            code.HasKey(c => c.SessionId);
            code.Property(c => c.SessionId).HasColumnName("session_id").ValueGeneratedNever(); // REF academic.sessions
            code.Property(c => c.Secret).HasColumnName("secret");
            code.Property(c => c.StepSeconds).HasColumnName("step_seconds").HasDefaultValue((short)30)
                .HasSentinel((short)0);
        });

        modelBuilder.Entity<LearningContractExtension>(extension =>
        {
            extension.ToTable("learning_contract_extensions", table => table.HasCheckConstraint(
                "ck_learning_contract_extensions_extra_steps", "extra_steps BETWEEN 1 AND 4"));
            extension.HasKey(e => e.StudentId);
            extension.Property(e => e.StudentId).HasColumnName("student_id").ValueGeneratedNever(); // REF identity.users
            extension.Property(e => e.ExtraSteps).HasColumnName("extra_steps");
        });
    }
}
