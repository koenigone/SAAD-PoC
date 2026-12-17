using AttendanceMonitoring.Attendance;

namespace AttendanceMonitoring.AnalyticsReporting
{
    // what a student sees for one module (FR03, figure 5b)
    public sealed record ModuleAttendanceView(AttendanceSummary Summary, IReadOnlyList<SessionAttendanceRow> Sessions);

    public sealed record SessionAttendanceRow(Guid SessionId, string Title, int TeachingWeek, DateTime StartsAt, AttendanceStatus Status);

    // attendance figures for one module, Counted = held sessions minus authorised absence and not recorded (BR18, BR20)
    public sealed record AttendanceSummary(int Attended, int Counted, int AuthorisedAbsences)
    {
        public int Threshold { get; } = 75;

        // whole percent, rounded down so that 74.9% is never shown as 75%; null while nothing is counted (UC003 AF2)
        public int? Percentage => Counted == 0 ? null : Attended * 100 / Counted;

        // BR14: compliant at 75% or more; null while nothing is counted
        public bool? IsCompliant => Counted == 0 ? null : Attended * 100 >= Threshold * Counted;
    }
}
