namespace AttendanceMonitoring.Attendance;

/// <summary>The six statuses in Figure 5 (AttendanceStatus enum).</summary>
public enum AttendanceStatus
{
    NotRecorded,
    Present,
    LateArrival,
    LeftEarly,
    AuthorisedAbsence,
    Absent,
}
