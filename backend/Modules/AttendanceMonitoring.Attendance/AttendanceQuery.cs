using AttendanceMonitoring.Attendance.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceMonitoring.Attendance;

internal sealed class AttendanceQuery(AttendanceDbContext db) : IAttendanceQuery
{
    public async Task<IReadOnlyList<AttendanceRecord>> GetStudentRecords(
        Guid studentId, IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default) =>
        await db.Records.AsNoTracking()
            .Where(r => r.StudentId == studentId && sessionIds.Contains(r.SessionId))
            .ToListAsync(cancellationToken);
}
