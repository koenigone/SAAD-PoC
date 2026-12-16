using AttendanceMonitoring.AcademicStructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.AcademicStructure
{
    /// <summary>
    /// read only queries over the timetable, enrolments and teaching allocations (figure 5b)
    ///
    /// the data is imported from the university systems, this module never changes it
    /// </summary>
    internal sealed class AcademicStructureService : IAcademicStructureQuery
    {
        private readonly AcademicStructureDbContext _db;
        private readonly TimeProvider _clock;

        public AcademicStructureService(AcademicStructureDbContext db, TimeProvider clock)
        {
            _db = db;
            _clock = clock;
        }

        public Task<Session?> GetSession(Guid sessionId, CancellationToken cancellationToken = default)
            => _db.Sessions.AsNoTracking().SingleOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

        public async Task<IReadOnlyList<Session>> GetSessionsInProgress(DateTime now, CancellationToken cancellationToken = default)
            => await _db.Sessions.AsNoTracking()
                .Where(s => s.StartsAt <= now && now < s.EndsAt)
                .OrderBy(s => s.StartsAt)
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<Session>> GetSessionsStarting(DateTime from, DateTime to, CancellationToken cancellationToken = default)
            => await _db.Sessions.AsNoTracking()
                .Where(s => from < s.StartsAt && s.StartsAt <= to)
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<Session>> GetSessionsEnding(DateTime from, DateTime to, CancellationToken cancellationToken = default)
            => await _db.Sessions.AsNoTracking()
                .Where(s => from < s.EndsAt && s.EndsAt <= to)
                .ToListAsync(cancellationToken);

        // students on the session's module, and in its teaching group if it has one
        public async Task<IReadOnlyList<Guid>> GetStudentsInSession(Guid sessionId, CancellationToken cancellationToken = default)
            => await (from s in _db.Sessions
                      join e in _db.Enrolments on s.ModuleOccurrenceId equals e.ModuleOccurrenceId
                      where s.Id == sessionId && (s.GroupName == null || s.GroupName == e.TeachingGroup)
                      select e.StudentId)
                .ToListAsync(cancellationToken);

        // sessions that have already started, oldest first
        public async Task<IReadOnlyList<Session>> GetHeldSessions(Guid moduleOccurrenceId, CancellationToken cancellationToken = default)
        {
            DateTime now = _clock.GetUtcNow().UtcDateTime;

            return await _db.Sessions.AsNoTracking()
                .Where(s => s.ModuleOccurrenceId == moduleOccurrenceId && s.StartsAt <= now)
                .OrderBy(s => s.StartsAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ModuleInfo>> GetStudentModules(Guid studentId, CancellationToken cancellationToken = default)
            => await (from e in _db.Enrolments
                      join m in _db.ModuleOccurrences on e.ModuleOccurrenceId equals m.Id
                      where e.StudentId == studentId
                      orderby m.Title
                      select new ModuleInfo(m.Id, m.ModuleCode, m.Title))
                .ToListAsync(cancellationToken);

        public Task<ModuleInfo?> GetModule(Guid moduleOccurrenceId, CancellationToken cancellationToken = default)
            => _db.ModuleOccurrences.AsNoTracking()
                .Where(m => m.Id == moduleOccurrenceId)
                .Select(m => new ModuleInfo(m.Id, m.ModuleCode, m.Title))
                .SingleOrDefaultAsync(cancellationToken);

        // the student's next session in their module and teaching group
        public Task<Session?> GetNextSessionFor(Guid studentId, DateTime now, CancellationToken cancellationToken = default)
            => (from s in _db.Sessions.AsNoTracking()
                join e in _db.Enrolments on s.ModuleOccurrenceId equals e.ModuleOccurrenceId
                where e.StudentId == studentId && s.StartsAt > now && (s.GroupName == null || s.GroupName == e.TeachingGroup)
                orderby s.StartsAt
                select s)
                .FirstOrDefaultAsync(cancellationToken);

        public async Task<IReadOnlyList<Session>> GetSessionsTaughtInProgress(Guid staffId, DateTime now, CancellationToken cancellationToken = default)
            => await (from s in _db.Sessions.AsNoTracking()
                      join a in _db.TeachingAllocations on s.Id equals a.SessionId
                      where a.StaffId == staffId && s.StartsAt <= now && now < s.EndsAt
                      orderby s.StartsAt
                      select s)
                .ToListAsync(cancellationToken);

        public Task<bool> IsTeaching(Guid staffId, Guid sessionId, CancellationToken cancellationToken = default)
            => _db.TeachingAllocations.AnyAsync(a => a.StaffId == staffId && a.SessionId == sessionId, cancellationToken);
    }
}
