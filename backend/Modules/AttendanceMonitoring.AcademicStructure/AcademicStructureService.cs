using AttendanceMonitoring.AcademicStructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.AcademicStructure;

internal sealed class AcademicStructureService(AcademicStructureDbContext db, TimeProvider clock) : IAcademicStructureQuery
{
    public Task<Session?> GetSession(Guid sessionId, CancellationToken cancellationToken = default) =>
        db.Sessions.AsNoTracking().SingleOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

    public async Task<IReadOnlyList<Session>> GetSessionsInProgress(DateTime now, CancellationToken cancellationToken = default) =>
        await db.Sessions.AsNoTracking()
            .Where(s => s.StartsAt <= now && now < s.EndsAt)
            .OrderBy(s => s.StartsAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Session>> GetSessionsStarting(DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await db.Sessions.AsNoTracking()
            .Where(s => from < s.StartsAt && s.StartsAt <= to)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Session>> GetSessionsEnding(DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await db.Sessions.AsNoTracking()
            .Where(s => from < s.EndsAt && s.EndsAt <= to)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetStudentsInSession(Guid sessionId, CancellationToken cancellationToken = default) =>
        await (from s in db.Sessions
               join e in db.Enrolments on s.ModuleOccurrenceId equals e.ModuleOccurrenceId
               where s.Id == sessionId && (s.GroupName == null || s.GroupName == e.TeachingGroup)
               select e.StudentId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Session>> GetHeldSessions(Guid moduleOccurrenceId, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return await db.Sessions.AsNoTracking()
            .Where(s => s.ModuleOccurrenceId == moduleOccurrenceId && s.StartsAt <= now)
            .OrderBy(s => s.StartsAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ModuleInfo>> GetStudentModules(Guid studentId, CancellationToken cancellationToken = default) =>
        await (from e in db.Enrolments
               join m in db.ModuleOccurrences on e.ModuleOccurrenceId equals m.Id
               where e.StudentId == studentId
               orderby m.Title
               select new ModuleInfo(m.Id, m.ModuleCode, m.Title))
            .ToListAsync(cancellationToken);

    public Task<ModuleInfo?> GetModule(Guid moduleOccurrenceId, CancellationToken cancellationToken = default) =>
        db.ModuleOccurrences.AsNoTracking()
            .Where(m => m.Id == moduleOccurrenceId)
            .Select(m => new ModuleInfo(m.Id, m.ModuleCode, m.Title))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Session?> GetNextSessionFor(Guid studentId, DateTime now, CancellationToken cancellationToken = default) =>
        (from s in db.Sessions.AsNoTracking()
         join e in db.Enrolments on s.ModuleOccurrenceId equals e.ModuleOccurrenceId
         where e.StudentId == studentId && s.StartsAt > now && (s.GroupName == null || s.GroupName == e.TeachingGroup)
         orderby s.StartsAt
         select s)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Session>> GetSessionsTaughtInProgress(Guid staffId, DateTime now, CancellationToken cancellationToken = default) =>
        await (from s in db.Sessions.AsNoTracking()
               join a in db.TeachingAllocations on s.Id equals a.SessionId
               where a.StaffId == staffId && s.StartsAt <= now && now < s.EndsAt
               orderby s.StartsAt
               select s)
            .ToListAsync(cancellationToken);

    public Task<bool> IsTeaching(Guid staffId, Guid sessionId, CancellationToken cancellationToken = default) =>
        db.TeachingAllocations.AnyAsync(a => a.StaffId == staffId && a.SessionId == sessionId, cancellationToken);
}
