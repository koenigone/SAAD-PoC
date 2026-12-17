using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.IdentityAccess;

namespace AttendanceMonitoring.AnalyticsReporting
{
    /// <summary>
    /// works out attendance on request from the other modules' interfaces (ADR02, figure 7)
    ///
    /// analytics and reporting owns no tables, so no stored total can go out of date
    /// </summary>
    internal sealed class AnalyticsService : IAttendanceAnalytics
    {
        private readonly IAttendanceQuery _attendance;
        private readonly IAcademicStructureQuery _academic;
        private readonly IAccessPolicy _access;

        public AnalyticsService(IAttendanceQuery attendance, IAcademicStructureQuery academic, IAccessPolicy access)
        {
            _attendance = attendance;
            _academic = academic;
            _access = access;
        }

        // the summary and the session rows for one module
        public async Task<ModuleAttendanceView?> GetModuleAttendance(
            Guid userId, Guid studentId, Guid moduleOccurrenceId, CancellationToken cancellationToken = default)
        {
            if (!await _access.CanViewAttendanceOf(userId, studentId, cancellationToken)) return null; // api answers 403

            // UC003 EF1: a module the student is not enrolled on is outside their scope, so 403
            var modules = await _academic.GetStudentModules(studentId, cancellationToken);
            if (!modules.Any(m => m.Id == moduleOccurrenceId)) return null;

            var sessions = await _academic.GetHeldSessions(moduleOccurrenceId, cancellationToken);
            var records = await _attendance.GetStudentRecords(studentId, sessions.Select(s => s.Id).ToList(), cancellationToken);
            var statusBySession = records.ToDictionary(r => r.SessionId, r => r.Status);

            // only sessions the student has an entry for are theirs (other teaching groups have none)
            var rows = sessions
                .Where(s => statusBySession.ContainsKey(s.Id))
                .Select(s => new SessionAttendanceRow(
                    s.Id,
                    s.GroupName == null ? s.Type : $"{s.Type} - Group {s.GroupName}",
                    s.TeachingWeek,
                    s.StartsAt,
                    statusBySession[s.Id]))
                .ToList();

            return new ModuleAttendanceView(BuildSummary(rows), rows);
        }

        public async Task<IReadOnlyList<ModuleInfo>?> GetStudentModules(
            Guid userId, Guid studentId, CancellationToken cancellationToken = default)
            => await _access.CanViewAttendanceOf(userId, studentId, cancellationToken)
                ? await _academic.GetStudentModules(studentId, cancellationToken)
                : null;

        // BR18 to BR20: authorised absence and not recorded are left out, the rest count
        internal static AttendanceSummary BuildSummary(IEnumerable<SessionAttendanceRow> rows)
        {
            var statuses = rows.Select(r => r.Status).ToList();
            var counted = statuses.Where(s => s is not (AttendanceStatus.AuthorisedAbsence or AttendanceStatus.NotRecorded)).ToList();

            return new AttendanceSummary(
                Attended: counted.Count(CountsAsAttended),
                Counted: counted.Count,
                AuthorisedAbsences: statuses.Count(s => s == AttendanceStatus.AuthorisedAbsence));
        }

        // BR19: present, late arrival and left early count as attended
        internal static bool CountsAsAttended(AttendanceStatus status)
            => status is AttendanceStatus.Present or AttendanceStatus.LateArrival or AttendanceStatus.LeftEarly;
    }
}
