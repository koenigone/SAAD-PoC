using AttendanceMonitoring.Attendance.Data;

namespace AttendanceMonitoring.Attendance;

/// <summary>Read-only access to attendance records for other modules, used by Analytics &amp; Reporting (Figure 5b).</summary>
public interface IAttendanceQuery
{
    Task<IReadOnlyList<AttendanceRecord>> GetStudentRecords(
        Guid studentId, IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default);
}
