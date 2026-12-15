using AttendanceMonitoring.AcademicStructure.Data;

namespace AttendanceMonitoring.AcademicStructure;

/// <summary>What other modules may ask Academic Structure (Figure 5b). More methods are added as features need them.</summary>
public interface IAcademicStructureQuery
{
    /// <summary>Sessions of a module occurrence that have already started, oldest first.</summary>
    Task<IReadOnlyList<Session>> GetHeldSessions(Guid moduleOccurrenceId, CancellationToken cancellationToken = default);
}
