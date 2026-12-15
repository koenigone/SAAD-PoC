namespace AttendanceMonitoring.AcademicStructure.Data;

/// <summary>academic.teaching_allocations: imported from the Staff Allocation System.</summary>
internal sealed class TeachingAllocation
{
    public Guid SessionId { get; set; }
    public Guid StaffId { get; set; }
}
