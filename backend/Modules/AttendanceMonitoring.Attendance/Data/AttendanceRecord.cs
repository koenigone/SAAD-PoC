namespace AttendanceMonitoring.Attendance.Data
{
    // attendance.attendance_records: created as NotRecorded by SessionLifecycleJob (figure 8)
    public sealed class AttendanceRecord
    {
        public Guid Id { get; set; }
        public Guid StudentId { get; set; }
        public Guid SessionId { get; set; }
        public AttendanceStatus Status { get; set; } = AttendanceStatus.NotRecorded;
        public DateTime? RecordedAt { get; set; }
    }
}
