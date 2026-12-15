namespace AttendanceMonitoring.Attendance.Data;

/// <summary>attendance.attendance_records: created as NotRecorded by SessionLifecycleJob (Figure 8).</summary>
internal sealed class AttendanceRecord
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid SessionId { get; set; }
    public AttendanceStatus Status { get; set; } = AttendanceStatus.NotRecorded;
    public DateTime? RecordedAt { get; set; }
}
