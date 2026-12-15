namespace AttendanceMonitoring.AnalyticsReporting;

public interface IAttendanceAnalytics
{
    /// <summary>Returns null when the user may not see this student's attendance (the API answers 403).</summary>
    Task<ModuleAttendanceView?> GetModuleAttendance(
        Guid userId, Guid studentId, Guid moduleOccurrenceId, CancellationToken cancellationToken = default);

    /// <summary>The modules a student may choose on My attendance. Null when the user is not that student.</summary>
    Task<IReadOnlyList<AcademicStructure.ModuleInfo>?> GetStudentModules(
        Guid userId, Guid studentId, CancellationToken cancellationToken = default);
}
