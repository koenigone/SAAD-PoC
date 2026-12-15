namespace AttendanceMonitoring.AcademicStructure.Data;

/// <summary>academic.module_occurrences: imported from the Student Record System.</summary>
internal sealed class ModuleOccurrence
{
    public Guid Id { get; set; }
    public string ModuleCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string AcademicYear { get; set; } = "";
    public short Semester { get; set; }
}
