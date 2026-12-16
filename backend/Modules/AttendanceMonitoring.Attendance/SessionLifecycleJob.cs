using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.AcademicStructure.Data;
using AttendanceMonitoring.Attendance.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AttendanceMonitoring.Attendance;

/// <summary>
/// Prepares and finalises sessions (Figure 8; BR16, BR17). Runs every minute in the Background Worker.
/// Safe to repeat: the unique (student_id, session_id) key means nothing is added twice,
/// and only entries still NotRecorded become Absent, so a recorded status is never overwritten.
/// </summary>
public sealed class SessionLifecycleJob(IServiceScopeFactory scopes, ILogger<SessionLifecycleJob> logger)
{
    private DateTime? lastRun;

    public async Task Run(DateTime now, CancellationToken cancellationToken = default)
    {
        // On start-up lastRun is 24 hours back, so a late or failed run catches up (note 4).
        var from = lastRun ?? now.AddHours(-24);

        await using var scope = scopes.CreateAsyncScope();
        var academic = scope.ServiceProvider.GetRequiredService<IAcademicStructureQuery>();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();

        // 24 hours ahead (note 1), then 15 minutes ahead for students enrolled since (note 2).
        var toPrepare = (await academic.GetSessionsStarting(from.AddHours(24), now.AddHours(24), cancellationToken))
            .Concat(await academic.GetSessionsStarting(from.AddMinutes(15), now.AddMinutes(15), cancellationToken))
            .DistinctBy(s => s.Id);
        foreach (var session in toPrepare)
        {
            await PrepareSession(db, academic, session, cancellationToken);
        }

        foreach (var session in await academic.GetSessionsEnding(from, now, cancellationToken))
        {
            await FinaliseSession(db, session, cancellationToken);
        }

        lastRun = now;
    }

    /// <summary>
    /// Development only: prepares the sessions in progress now. The development seed moves the class in progress
    /// to the present when the API starts; if the Worker's first run went by before that, Run never sees it
    /// (it only looks ahead from lastRun), so the API calls this after seeding. Safe to repeat, like Run.
    /// </summary>
    public async Task PrepareSessionsInProgress(DateTime now, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var academic = scope.ServiceProvider.GetRequiredService<IAcademicStructureQuery>();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
        foreach (var session in await academic.GetSessionsInProgress(now, cancellationToken))
        {
            await PrepareSession(db, academic, session, cancellationToken);
        }
    }

    /// <summary>Adds the SessionCode and a NotRecorded entry per student, skipping any that exist.</summary>
    internal async Task PrepareSession(
        AttendanceDbContext db, IAcademicStructureQuery academic, Session session, CancellationToken cancellationToken)
    {
        var students = await academic.GetStudentsInSession(session.Id, cancellationToken);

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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var added = 0;
        foreach (var studentId in students)
        {
            added += await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO attendance.attendance_records (id, student_id, session_id, status)
                VALUES ({Guid.NewGuid()}, {studentId}, {session.Id}, 'NotRecorded')
                ON CONFLICT (student_id, session_id) DO NOTHING
                """, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Prepared session {SessionId}: {Added} new entries for {Students} students", session.Id, added, students.Count);
    }

    /// <summary>Turns entries still NotRecorded into Absent; recorded statuses stay (BR17).</summary>
    internal async Task FinaliseSession(AttendanceDbContext db, Session session, CancellationToken cancellationToken)
    {
        var updated = await db.Records
            .Where(r => r.SessionId == session.Id && r.Status == AttendanceStatus.NotRecorded)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, AttendanceStatus.Absent), cancellationToken);
        logger.LogInformation("Finalised session {SessionId}: {Updated} entries marked Absent", session.Id, updated);
    }
}
