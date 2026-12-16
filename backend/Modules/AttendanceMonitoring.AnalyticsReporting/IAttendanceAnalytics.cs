namespace AttendanceMonitoring.AnalyticsReporting
{
    public interface IAttendanceAnalytics
    {
        // returns null when the user may not see this student's attendance (the api answers 403)
        Task<ModuleAttendanceView?> GetModuleAttendance(
            Guid userId, Guid studentId, Guid moduleOccurrenceId, CancellationToken cancellationToken = default);

        // the modules a student may choose on my attendance, null when the user is not that student
        Task<IReadOnlyList<AcademicStructure.ModuleInfo>?> GetStudentModules(
            Guid userId, Guid studentId, CancellationToken cancellationToken = default);
    }
}
