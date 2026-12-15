using AttendanceMonitoring.AcademicStructure.Data;
using AttendanceMonitoring.Attendance.Data;

namespace AttendanceMonitoring.Attendance;

/// <summary>One value per registration result; each has a screen (Figure 4, Figure 6b).</summary>
public enum RegistrationOutcome
{
    Recorded,
    CodeNotAccepted,
    AlreadyRegistered,
    NotInSession,
    SessionNotOpen,
}

/// <summary>The session the student is in now (Figure 6a). Shows that extra time applies, never why.</summary>
public sealed record OpenRegistration(Session Session, AttendanceStatus Status, bool HasExtraTime);

public sealed record RegistrationResult(RegistrationOutcome Outcome, AttendanceRecord? Record = null);

/// <summary>What the tutor's screen shows: the code, seconds until it changes and the live count.</summary>
public sealed record CodeDisplay(string Code, int SecondsLeft, int Registered, int Expected);

/// <summary>A session with its module title, for screens that name the module.</summary>
public sealed record SessionWithModule(Session Session, string ModuleTitle, string ModuleCode);
