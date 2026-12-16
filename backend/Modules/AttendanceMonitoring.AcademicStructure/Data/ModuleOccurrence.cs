namespace AttendanceMonitoring.AcademicStructure.Data
{
    // academic.module_occurrences: imported from the student record system
    internal sealed class ModuleOccurrence
    {
        public Guid Id { get; set; }
        public string ModuleCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string AcademicYear { get; set; } = string.Empty;
        public short Semester { get; set; }
    }
}
