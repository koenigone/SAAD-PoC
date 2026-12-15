using AttendanceMonitoring.AcademicStructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.AcademicStructure;

internal sealed class AcademicStructureQuery(AcademicStructureDbContext db, TimeProvider clock) : IAcademicStructureQuery
{
    public async Task<IReadOnlyList<Session>> GetHeldSessions(Guid moduleOccurrenceId, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return await db.Sessions.AsNoTracking()
            .Where(s => s.ModuleOccurrenceId == moduleOccurrenceId && s.StartsAt <= now)
            .OrderBy(s => s.StartsAt)
            .ToListAsync(cancellationToken);
    }
}
