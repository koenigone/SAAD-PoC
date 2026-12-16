using AttendanceMonitoring.Attendance.Data;

namespace AttendanceMonitoring.Attendance
{
    // read only access to attendance records for other modules, used by analytics and reporting (figure 5b)
    public interface IAttendanceQuery
    {
        Task<IReadOnlyList<AttendanceRecord>> GetStudentRecords(
            Guid studentId, IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default);
    }
}
