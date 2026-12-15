using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.AcademicStructure.Data;
using AttendanceMonitoring.Attendance.Data;
using AttendanceMonitoring.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.Attendance;

/// <summary>Facade of the Attendance module (Figure 5a): registration, the tutor's code and read-only records.</summary>
internal sealed class AttendanceService(
    AttendanceDbContext db, IAcademicStructureQuery academic, IAccessPolicy access, TimeProvider clock)
    : IAttendanceService, IAttendanceQuery
{
    /// <summary>Figure 6a: the session in progress that this student has an entry for, if any.</summary>
    public async Task<OpenRegistration?> GetOpenRegistration(Guid studentId, DateTime now, CancellationToken cancellationToken = default)
    {
        var sessions = await academic.GetSessionsInProgress(now, cancellationToken);
        var sessionIds = sessions.Select(s => s.Id).ToList();
        var entry = await db.Records.AsNoTracking()
            .Where(r => r.StudentId == studentId && sessionIds.Contains(r.SessionId))
            .FirstOrDefaultAsync(cancellationToken);
        if (entry is null)
        {
            return null;
        }

        var extraSteps = await ExtraStepsFor(studentId, cancellationToken);
        return new OpenRegistration(sessions.First(s => s.Id == entry.SessionId), entry.Status, extraSteps > 0);
    }

    /// <summary>
    /// Figure 6b. Checks run in a fixed order: access, then session and entry, then the code.
    /// Every refusal comes before any write, so a refused request changes nothing.
    /// </summary>
    public async Task<RegistrationResult?> RegisterWithCode(Guid studentId, Guid sessionId, string code, CancellationToken cancellationToken = default)
    {
        if (!await access.CanRegisterFor(studentId, sessionId, cancellationToken))
        {
            return null;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var session = await academic.GetSession(sessionId, cancellationToken);
        var entry = await db.Records.AsNoTracking()
            .SingleOrDefaultAsync(r => r.StudentId == studentId && r.SessionId == sessionId, cancellationToken);
        var sessionCode = await db.SessionCodes.AsNoTracking().SingleOrDefaultAsync(c => c.SessionId == sessionId, cancellationToken);
        var extraSteps = await ExtraStepsFor(studentId, cancellationToken);

        if (entry is null || sessionCode is null)
        {
            return new RegistrationResult(RegistrationOutcome.NotInSession);
        }
        if (session is null || !IsInProgress(session, now))
        {
            return new RegistrationResult(RegistrationOutcome.SessionNotOpen, entry);
        }
        if (entry.Status != AttendanceStatus.NotRecorded)
        {
            return new RegistrationResult(RegistrationOutcome.AlreadyRegistered, entry);
        }
        if (!sessionCode.Accepts(code, now, extraSteps))
        {
            return new RegistrationResult(RegistrationOutcome.CodeNotAccepted);
        }

        // One conditional update: only an entry still NotRecorded changes. If the same student submits twice
        // at once, PostgreSQL locks the row, the second update finds it already Present and changes nothing.
        var status = DecideStatus(session, now);
        var updated = await db.Records
            .Where(r => r.Id == entry.Id && r.Status == AttendanceStatus.NotRecorded)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, status).SetProperty(r => r.RecordedAt, now), cancellationToken);

        var saved = await db.Records.AsNoTracking().SingleAsync(r => r.Id == entry.Id, cancellationToken);
        return new RegistrationResult(updated == 1 ? RegistrationOutcome.Recorded : RegistrationOutcome.AlreadyRegistered, saved);
    }

    public async Task<NextSessionResult?> GetNextSession(Guid studentId, DateTime now, CancellationToken cancellationToken = default)
    {
        if (!await access.CanViewAttendanceOf(studentId, studentId, cancellationToken))
        {
            return null;
        }

        var next = await academic.GetNextSessionFor(studentId, now, cancellationToken);
        return new NextSessionResult(next is null ? null : await WithModule(next, cancellationToken));
    }

    public async Task<SessionWithModule?> GetCurrentTeachingSession(Guid tutorId, DateTime now, CancellationToken cancellationToken = default)
    {
        foreach (var session in await academic.GetSessionsTaughtInProgress(tutorId, now, cancellationToken))
        {
            if (await access.CanDisplayCode(tutorId, session.Id, cancellationToken))
            {
                return await WithModule(session, cancellationToken);
            }
        }
        return null;
    }

    private async Task<SessionWithModule> WithModule(Session session, CancellationToken cancellationToken)
    {
        var module = await academic.GetModule(session.ModuleOccurrenceId, cancellationToken);
        return new(session, module?.Title ?? "", module?.ModuleCode ?? "");
    }

    /// <summary>The tutor's code screen: only for a session they teach (CanDisplayCode, Table 7).</summary>
    public async Task<CodeDisplay?> GetCodeDisplay(Guid tutorId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (!await access.CanDisplayCode(tutorId, sessionId, cancellationToken))
        {
            return null;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var sessionCode = await db.SessionCodes.AsNoTracking().SingleOrDefaultAsync(c => c.SessionId == sessionId, cancellationToken);
        if (sessionCode is null)
        {
            throw new SessionNotPreparedException();
        }

        var counts = await db.Records.AsNoTracking()
            .Where(r => r.SessionId == sessionId)
            .GroupBy(_ => 1)
            .Select(g => new { Expected = g.Count(), Registered = g.Count(r => r.Status != AttendanceStatus.NotRecorded && r.RecordedAt != null) })
            .SingleOrDefaultAsync(cancellationToken);
        return new CodeDisplay(sessionCode.CodeAt(now), sessionCode.SecondsLeft(now), counts?.Registered ?? 0, counts?.Expected ?? 0);
    }

    /// <summary>Figure 7: read-only records for Analytics &amp; Reporting.</summary>
    public async Task<IReadOnlyList<AttendanceRecord>> GetStudentRecords(
        Guid studentId, IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default) =>
        await db.Records.AsNoTracking()
            .Where(r => r.StudentId == studentId && sessionIds.Contains(r.SessionId))
            .ToListAsync(cancellationToken);

    /// <summary>A valid code always records Present (BR17).</summary>
    internal static AttendanceStatus DecideStatus(Session session, DateTime now) => AttendanceStatus.Present;

    private static bool IsInProgress(Session session, DateTime now) => session.StartsAt <= now && now < session.EndsAt;

    private async Task<int> ExtraStepsFor(Guid studentId, CancellationToken cancellationToken) =>
        await db.Extensions.AsNoTracking()
            .Where(e => e.StudentId == studentId)
            .Select(e => (int)e.ExtraSteps)
            .SingleOrDefaultAsync(cancellationToken);
}

/// <summary>The session has no code yet because SessionLifecycleJob has not prepared it.</summary>
public sealed class SessionNotPreparedException() : Exception("This session has not been prepared yet.");
