namespace AttendanceMonitoring.AcademicStructure.Data
{
    // academic.teaching_allocations: imported from the staff allocation system
    internal sealed class TeachingAllocation
    {
        public Guid SessionId { get; set; }
        public Guid StaffId { get; set; }
    }
}
