using AttendanceMonitoring.Attendance;

namespace AttendanceMonitoring.AnalyticsReporting;

/// <summary>What a student sees for one module (FR03, Figure 5b).</summary>
public sealed record ModuleAttendanceView(AttendanceSummary Summary, IReadOnlyList<SessionAttendanceRow> Sessions);

public sealed record SessionAttendanceRow(Guid SessionId, string Title, int TeachingWeek, DateTime StartsAt, AttendanceStatus Status);

/// <summary>
/// Attendance figures for one module. Counted = held sessions minus Authorised Absence and Not Recorded (BR18, BR20).
/// </summary>
public sealed record AttendanceSummary(int Attended, int Counted, int AuthorisedAbsences)
{
    public int Threshold { get; } = 75;

    /// <summary>Whole percent, rounded down so that 74.9% is never shown as 75%.</summary>
    public int Percentage => Counted == 0 ? 100 : Attended * 100 / Counted;

    /// <summary>BR14: compliant at 75% or more. With nothing counted yet, nothing has been missed.</summary>
    public bool IsCompliant => Attended * 100 >= Threshold * Counted;
}
