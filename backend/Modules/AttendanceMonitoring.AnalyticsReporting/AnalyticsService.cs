using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.IdentityAccess;

namespace AttendanceMonitoring.AnalyticsReporting;

/// <summary>
/// Works out attendance on request from the other modules' interfaces, so Analytics &amp; Reporting
/// owns no tables and no stored total can go out of date (ADR02, Figure 7).
/// </summary>
internal sealed class AnalyticsService(
    IAttendanceQuery attendance, IAcademicStructureQuery academic, IAccessPolicy access) : IAttendanceAnalytics
{
    public async Task<ModuleAttendanceView?> GetModuleAttendance(
        Guid userId, Guid studentId, Guid moduleOccurrenceId, CancellationToken cancellationToken = default)
    {
        if (!await access.CanViewAttendanceOf(userId, studentId, cancellationToken))
        {
            return null;
        }

        var sessions = await academic.GetHeldSessions(moduleOccurrenceId, cancellationToken);
        var records = await attendance.GetStudentRecords(studentId, sessions.Select(s => s.Id).ToList(), cancellationToken);
        var statusBySession = records.ToDictionary(r => r.SessionId, r => r.Status);

        // Only sessions the student has an entry for are theirs (other teaching groups have none).
        var rows = sessions
            .Where(s => statusBySession.ContainsKey(s.Id))
            .Select(s => new SessionAttendanceRow(
                s.Id,
                s.GroupName is null ? s.Type : $"{s.Type} - Group {s.GroupName}",
                s.TeachingWeek,
                s.StartsAt,
                statusBySession[s.Id]))
            .ToList();

        return new ModuleAttendanceView(BuildSummary(rows), rows);
    }

    public async Task<IReadOnlyList<ModuleInfo>?> GetStudentModules(
        Guid userId, Guid studentId, CancellationToken cancellationToken = default) =>
        await access.CanViewAttendanceOf(userId, studentId, cancellationToken)
            ? await academic.GetStudentModules(studentId, cancellationToken)
            : null;

    /// <summary>BR18 to BR20: Authorised Absence and Not Recorded are left out; the rest count.</summary>
    internal static AttendanceSummary BuildSummary(IEnumerable<SessionAttendanceRow> rows)
    {
        var statuses = rows.Select(r => r.Status).ToList();
        var counted = statuses.Where(s => s is not (AttendanceStatus.AuthorisedAbsence or AttendanceStatus.NotRecorded)).ToList();
        return new AttendanceSummary(
            Attended: counted.Count(CountsAsAttended),
            Counted: counted.Count,
            AuthorisedAbsences: statuses.Count(s => s == AttendanceStatus.AuthorisedAbsence));
    }

    /// <summary>BR19: Present, Late arrival and Left early count as attended.</summary>
    internal static bool CountsAsAttended(AttendanceStatus status) =>
        status is AttendanceStatus.Present or AttendanceStatus.LateArrival or AttendanceStatus.LeftEarly;
}
