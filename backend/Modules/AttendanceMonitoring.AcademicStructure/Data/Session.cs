namespace AttendanceMonitoring.AcademicStructure.Data;

/// <summary>academic.sessions: imported from the Timetabling System. Times are stored in UTC.</summary>
internal sealed class Session
{
    public Guid Id { get; set; }
    public Guid ModuleOccurrenceId { get; set; }
    public string Type { get; set; } = "";
    public string? GroupName { get; set; }
    public short TeachingWeek { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Room { get; set; } = "";
}
