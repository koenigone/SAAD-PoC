using AttendanceMonitoring.AcademicStructure.Data;

namespace AttendanceMonitoring.AcademicStructure
{
    // a module occurrence as other modules see it
    public sealed record ModuleInfo(Guid Id, string ModuleCode, string Title);

    // what other modules may ask academic structure (figure 5b), read only
    public interface IAcademicStructureQuery
    {
        Task<Session?> GetSession(Guid sessionId, CancellationToken cancellationToken = default);

        // sessions where starts_at <= now < ends_at
        Task<IReadOnlyList<Session>> GetSessionsInProgress(DateTime now, CancellationToken cancellationToken = default);

        // sessions with from < starts_at <= to
        Task<IReadOnlyList<Session>> GetSessionsStarting(DateTime from, DateTime to, CancellationToken cancellationToken = default);

        // sessions with from < ends_at <= to
        Task<IReadOnlyList<Session>> GetSessionsEnding(DateTime from, DateTime to, CancellationToken cancellationToken = default);

        // students enrolled on the session's module occurrence (and its teaching group, if it has one)
        Task<IReadOnlyList<Guid>> GetStudentsInSession(Guid sessionId, CancellationToken cancellationToken = default);

        // sessions of a module occurrence that have already started, oldest first
        Task<IReadOnlyList<Session>> GetHeldSessions(Guid moduleOccurrenceId, CancellationToken cancellationToken = default);

        // module occurrences the student is enrolled on, by title
        Task<IReadOnlyList<ModuleInfo>> GetStudentModules(Guid studentId, CancellationToken cancellationToken = default);

        Task<ModuleInfo?> GetModule(Guid moduleOccurrenceId, CancellationToken cancellationToken = default);

        // the student's next session (their module and teaching group) starting after now
        Task<Session?> GetNextSessionFor(Guid studentId, DateTime now, CancellationToken cancellationToken = default);

        // sessions in progress now that this member of staff is allocated to teach
        Task<IReadOnlyList<Session>> GetSessionsTaughtInProgress(Guid staffId, DateTime now, CancellationToken cancellationToken = default);

        Task<bool> IsTeaching(Guid staffId, Guid sessionId, CancellationToken cancellationToken = default);
    }
}
