using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.AcademicStructure.Data;
using AttendanceMonitoring.Attendance.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AttendanceMonitoring.Attendance
{
    /// <summary>
    /// prepares and finalises sessions (figure 8; BR16, BR17), runs every minute in the background worker
    ///
    /// breakdown:
    /// -preparing a session: its SessionCode and a NotRecorded entry per student
    /// -finalising a session: entries still NotRecorded become Absent
    ///
    /// safe to repeat: the unique (student_id, session_id) key means nothing is added twice,
    /// and only entries still NotRecorded become Absent, so a recorded status is never overwritten
    /// </summary>
    public sealed class SessionLifecycleJob
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<SessionLifecycleJob> _logger;
        private DateTime? _lastRun;

        public SessionLifecycleJob(IServiceScopeFactory scopes, ILogger<SessionLifecycleJob> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        public async Task Run(DateTime now, CancellationToken cancellationToken = default)
        {
            // on start up lastRun is 24 hours back, so a late or failed run catches up (note 4)
            DateTime from = _lastRun ?? now.AddHours(-24);

            await using var scope = _scopes.CreateAsyncScope();
            var academic = scope.ServiceProvider.GetRequiredService<IAcademicStructureQuery>();
            var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();

            // 24 hours ahead (note 1), then 15 minutes ahead for students enrolled since (note 2)
            var toPrepare = (await academic.GetSessionsStarting(from.AddHours(24), now.AddHours(24), cancellationToken))
                .Concat(await academic.GetSessionsStarting(from.AddMinutes(15), now.AddMinutes(15), cancellationToken))
                .DistinctBy(s => s.Id);

            foreach (var session in toPrepare)
                await PrepareSession(db, academic, session, cancellationToken);

            foreach (var session in await academic.GetSessionsEnding(from, now, cancellationToken))
                await FinaliseSession(db, session, cancellationToken);

            _lastRun = now;
        }

        /* development only: prepares the sessions in progress now
         * the development seed moves the class in progress to the present when the api starts
         * if the worker's first run went by before that, Run never sees it (it only looks ahead from lastRun)
         * so the api calls this after seeding, safe to repeat like Run
         */
        public async Task PrepareSessionsInProgress(DateTime now, CancellationToken cancellationToken = default)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var academic = scope.ServiceProvider.GetRequiredService<IAcademicStructureQuery>();
            var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();

            foreach (var session in await academic.GetSessionsInProgress(now, cancellationToken))
                await PrepareSession(db, academic, session, cancellationToken);
        }

        // adds the SessionCode and a NotRecorded entry per student, skipping any that exist
        internal async Task PrepareSession(
            AttendanceDbContext db, IAcademicStructureQuery academic, Session session, CancellationToken cancellationToken)
        {
            var students = await academic.GetStudentsInSession(session.Id, cancellationToken);

            // create the session code once
            if (!await db.SessionCodes.AnyAsync(c => c.SessionId == session.Id, cancellationToken))
            {
                db.SessionCodes.Add(SessionCode.CreateFor(session.Id));
                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
                {
                    db.ChangeTracker.Clear(); // another run created it first: keep that one
                }
            }

            // one NotRecorded entry per student, existing entries are left alone
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            int added = 0;
            foreach (Guid studentId in students)
            {
                added += await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO attendance.attendance_records (id, student_id, session_id, status)
                    VALUES ({Guid.NewGuid()}, {studentId}, {session.Id}, 'NotRecorded')
                    ON CONFLICT (student_id, session_id) DO NOTHING
                    """, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            _logger.LogInformation("Prepared session {SessionId}: {Added} new entries for {Students} students", session.Id, added, students.Count);
        }

        // turns entries still NotRecorded into Absent, recorded statuses stay (BR17)
        internal async Task FinaliseSession(AttendanceDbContext db, Session session, CancellationToken cancellationToken)
        {
            int updated = await db.Records
                .Where(r => r.SessionId == session.Id && r.Status == AttendanceStatus.NotRecorded)
                .ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, AttendanceStatus.Absent), cancellationToken);

            _logger.LogInformation("Finalised session {SessionId}: {Updated} entries marked Absent", session.Id, updated);
        }
    }
}
