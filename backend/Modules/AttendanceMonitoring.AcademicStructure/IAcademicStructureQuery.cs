using AttendanceMonitoring.AcademicStructure.Data;

namespace AttendanceMonitoring.AcademicStructure;

/// <summary>A module occurrence as other modules see it.</summary>
public sealed record ModuleInfo(Guid Id, string ModuleCode, string Title);

/// <summary>What other modules may ask Academic Structure (Figure 5b). Read-only.</summary>
public interface IAcademicStructureQuery
{
    Task<Session?> GetSession(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Sessions where starts_at &lt;= now &lt; ends_at.</summary>
    Task<IReadOnlyList<Session>> GetSessionsInProgress(DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Sessions with from &lt; starts_at &lt;= to.</summary>
    Task<IReadOnlyList<Session>> GetSessionsStarting(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Sessions with from &lt; ends_at &lt;= to.</summary>
    Task<IReadOnlyList<Session>> GetSessionsEnding(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Students enrolled on the session's module occurrence (and its teaching group, if it has one).</summary>
    Task<IReadOnlyList<Guid>> GetStudentsInSession(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Sessions of a module occurrence that have already started, oldest first.</summary>
    Task<IReadOnlyList<Session>> GetHeldSessions(Guid moduleOccurrenceId, CancellationToken cancellationToken = default);

    /// <summary>Module occurrences the student is enrolled on, by title.</summary>
    Task<IReadOnlyList<ModuleInfo>> GetStudentModules(Guid studentId, CancellationToken cancellationToken = default);

    Task<ModuleInfo?> GetModule(Guid moduleOccurrenceId, CancellationToken cancellationToken = default);

    /// <summary>The student's next session (their module and teaching group) starting after now.</summary>
    Task<Session?> GetNextSessionFor(Guid studentId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Sessions in progress now that this member of staff is allocated to teach.</summary>
    Task<IReadOnlyList<Session>> GetSessionsTaughtInProgress(Guid staffId, DateTime now, CancellationToken cancellationToken = default);

    Task<bool> IsTeaching(Guid staffId, Guid sessionId, CancellationToken cancellationToken = default);
}
