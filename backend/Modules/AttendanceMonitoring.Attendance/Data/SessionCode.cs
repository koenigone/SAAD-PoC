namespace AttendanceMonitoring.Attendance.Data;

/// <summary>attendance.session_codes: created by SessionLifecycleJob. The secret is encrypted before it is saved (Table 6).</summary>
internal sealed class SessionCode
{
    public Guid SessionId { get; set; }
    public byte[] Secret { get; set; } = [];
    public short StepSeconds { get; set; } = 30;
}
