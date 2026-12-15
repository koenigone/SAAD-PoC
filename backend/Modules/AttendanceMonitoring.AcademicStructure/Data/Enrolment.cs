namespace AttendanceMonitoring.AcademicStructure.Data;

/// <summary>academic.enrolments: imported from the Student Record System.</summary>
internal sealed class Enrolment
{
    public Guid ModuleOccurrenceId { get; set; }
    public Guid StudentId { get; set; }
    public string? TeachingGroup { get; set; }
}
