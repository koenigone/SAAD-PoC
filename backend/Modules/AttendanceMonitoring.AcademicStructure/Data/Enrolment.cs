namespace AttendanceMonitoring.AcademicStructure.Data
{
    // academic.enrolments: imported from the student record system
    internal sealed class Enrolment
    {
        public Guid ModuleOccurrenceId { get; set; }
        public Guid StudentId { get; set; }
        public string? TeachingGroup { get; set; }
    }
}
