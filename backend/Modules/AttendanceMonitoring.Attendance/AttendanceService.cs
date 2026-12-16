using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.AcademicStructure.Data;
using AttendanceMonitoring.Attendance.Data;
using AttendanceMonitoring.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.Attendance
{
    /// <summary>
    /// facade of the attendance module (figure 5a)
    ///
    /// breakdown:
    /// -finding the session a student can register for now (figure 6a)
    /// -registering a student with the code on the tutor's screen (figure 6b)
    /// -giving the tutor the current code and the live count
    /// -giving analytics and reporting read only records (figure 7)
    ///
    /// who may do what is decided by IAccessPolicy, timetable data comes from IAcademicStructureQuery
    /// </summary>
    internal sealed class AttendanceService : IAttendanceService, IAttendanceQuery
    {
        private readonly AttendanceDbContext _db;
        private readonly IAcademicStructureQuery _academic;
        private readonly IAccessPolicy _access;
        private readonly TimeProvider _clock;

        public AttendanceService(AttendanceDbContext db, IAcademicStructureQuery academic, IAccessPolicy access, TimeProvider clock)
        {
            _db = db;
            _academic = academic;
            _access = access;
            _clock = clock;
        }

        // the session in progress that this student has an entry for, if any (figure 6a)
        public async Task<OpenRegistration?> GetOpenRegistration(Guid studentId, DateTime now, CancellationToken cancellationToken = default)
        {
            var sessions = await _academic.GetSessionsInProgress(now, cancellationToken);
            var sessionIds = sessions.Select(s => s.Id).ToList();

            var entry = await _db.Records.AsNoTracking()
                .Where(r => r.StudentId == studentId && sessionIds.Contains(r.SessionId))
                .FirstOrDefaultAsync(cancellationToken);

            if (entry == null) return null; // nothing to register for

            int extraSteps = await ExtraStepsFor(studentId, cancellationToken);
            return new OpenRegistration(sessions.First(s => s.Id == entry.SessionId), entry.Status, extraSteps > 0);
        }

        /* register a student with the code they typed (figure 6b)
         * checks run in a fixed order: access, then session and entry, then the code
         * every refusal comes before any write, so a refused request changes nothing
         */
        public async Task<RegistrationResult?> RegisterWithCode(Guid studentId, Guid sessionId, string code, CancellationToken cancellationToken = default)
        {
            if (!await _access.CanRegisterFor(studentId, sessionId, cancellationToken)) return null; // api answers 403

            DateTime now = _clock.GetUtcNow().UtcDateTime;
            var session = await _academic.GetSession(sessionId, cancellationToken);
            var entry = await _db.Records.AsNoTracking().SingleOrDefaultAsync(r => r.StudentId == studentId && r.SessionId == sessionId, cancellationToken);
            var sessionCode = await _db.SessionCodes.AsNoTracking().SingleOrDefaultAsync(c => c.SessionId == sessionId, cancellationToken);
            int extraSteps = await ExtraStepsFor(studentId, cancellationToken);

            if (entry == null || sessionCode == null) return new RegistrationResult(RegistrationOutcome.NotInSession);

            if (session == null || !IsInProgress(session, now)) return new RegistrationResult(RegistrationOutcome.SessionNotOpen, entry);

            if (entry.Status != AttendanceStatus.NotRecorded) return new RegistrationResult(RegistrationOutcome.AlreadyRegistered, entry);

            if (!sessionCode.Accepts(code, now, extraSteps)) return new RegistrationResult(RegistrationOutcome.CodeNotAccepted);

            // one conditional update: only an entry still NotRecorded changes. If the same student submits twice
            // at once, PostgreSQL locks the row, the second update finds it already Present and changes nothing.
            AttendanceStatus status = DecideStatus(session, now);
            int updated = await _db.Records
                .Where(r => r.Id == entry.Id && r.Status == AttendanceStatus.NotRecorded)
                .ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, status).SetProperty(r => r.RecordedAt, now), cancellationToken);

            var saved = await _db.Records.AsNoTracking().SingleAsync(r => r.Id == entry.Id, cancellationToken);
            return new RegistrationResult(updated == 1 ? RegistrationOutcome.Recorded : RegistrationOutcome.AlreadyRegistered, saved);
        }

        // next class for the nothing to register screen
        public async Task<NextSessionResult?> GetNextSession(Guid studentId, DateTime now, CancellationToken cancellationToken = default)
        {
            if (!await _access.CanViewAttendanceOf(studentId, studentId, cancellationToken)) return null; // not a student

            var next = await _academic.GetNextSessionFor(studentId, now, cancellationToken);
            return new NextSessionResult(next == null ? null : await WithModule(next, cancellationToken));
        }

        // the session in progress that this tutor teaches, if any
        public async Task<SessionWithModule?> GetCurrentTeachingSession(Guid tutorId, DateTime now, CancellationToken cancellationToken = default)
        {
            foreach (var session in await _academic.GetSessionsTaughtInProgress(tutorId, now, cancellationToken))
            {
                if (await _access.CanDisplayCode(tutorId, session.Id, cancellationToken))
                    return await WithModule(session, cancellationToken);
            }

            return null;
        }

        // add the module title and code to a session for the screens that name the module
        private async Task<SessionWithModule> WithModule(Session session, CancellationToken cancellationToken)
        {
            var module = await _academic.GetModule(session.ModuleOccurrenceId, cancellationToken);
            return new(session, module?.Title ?? string.Empty, module?.ModuleCode ?? string.Empty);
        }

        // the tutor's code screen, only for a session they teach (CanDisplayCode, table 7)
        public async Task<CodeDisplay?> GetCodeDisplay(Guid tutorId, Guid sessionId, CancellationToken cancellationToken = default)
        {
            if (!await _access.CanDisplayCode(tutorId, sessionId, cancellationToken)) return null; // api answers 403

            DateTime now = _clock.GetUtcNow().UtcDateTime;
            var sessionCode = await _db.SessionCodes.AsNoTracking().SingleOrDefaultAsync(c => c.SessionId == sessionId, cancellationToken);
            if (sessionCode == null) throw new SessionNotPreparedException(); // worker has not prepared it yet

            // expected and registered students for the live count
            var counts = await _db.Records.AsNoTracking()
                .Where(r => r.SessionId == sessionId)
                .GroupBy(_ => 1)
                .Select(g => new { Expected = g.Count(), Registered = g.Count(r => r.Status != AttendanceStatus.NotRecorded && r.RecordedAt != null) })
                .SingleOrDefaultAsync(cancellationToken);

            return new CodeDisplay(sessionCode.CodeAt(now), sessionCode.SecondsLeft(now), counts?.Registered ?? 0, counts?.Expected ?? 0);
        }

        // read only records for analytics and reporting (figure 7)
        public async Task<IReadOnlyList<AttendanceRecord>> GetStudentRecords(
            Guid studentId, IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default)
            => await _db.Records.AsNoTracking()
                .Where(r => r.StudentId == studentId && sessionIds.Contains(r.SessionId))
                .ToListAsync(cancellationToken);

        // a valid code always records Present (BR17)
        internal static AttendanceStatus DecideStatus(Session session, DateTime now) => AttendanceStatus.Present;

        private static bool IsInProgress(Session session, DateTime now) => session.StartsAt <= now && now < session.EndsAt;

        // extra 30 second steps from the student's learning contract, 0 when they have none
        private async Task<int> ExtraStepsFor(Guid studentId, CancellationToken cancellationToken)
            => await _db.Extensions.AsNoTracking()
                .Where(e => e.StudentId == studentId)
                .Select(e => (int)e.ExtraSteps)
                .SingleOrDefaultAsync(cancellationToken);
    }

    // the session has no code yet because SessionLifecycleJob has not prepared it
    public sealed class SessionNotPreparedException : Exception
    {
        public SessionNotPreparedException() : base("This session has not been prepared yet.") { }
    }
}
