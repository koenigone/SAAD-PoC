namespace AttendanceMonitoring.AcademicStructure.Data
{
    // academic.sessions: imported from the timetabling system, times are stored in UTC
    public sealed class Session
    {
        public Guid Id { get; set; }
        public Guid ModuleOccurrenceId { get; set; }
        public string Type { get; set; } = string.Empty;
        public string? GroupName { get; set; }
        public short TeachingWeek { get; set; }
        public DateTime StartsAt { get; set; }
        public DateTime EndsAt { get; set; }
        public string Room { get; set; } = string.Empty;
    }
}
