namespace AttendanceMonitoring.Attendance.Data;

/// <summary>attendance.learning_contract_extensions: only the number of extra steps, no reason or health data.</summary>
internal sealed class LearningContractExtension
{
    public Guid StudentId { get; set; }
    public short ExtraSteps { get; set; }
}
