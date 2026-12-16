namespace AttendanceMonitoring.Attendance.Data
{
    // attendance.learning_contract_extensions: only the number of extra steps, no reason or health data
    internal sealed class LearningContractExtension
    {
        public Guid StudentId { get; set; }
        public short ExtraSteps { get; set; }
    }
}
