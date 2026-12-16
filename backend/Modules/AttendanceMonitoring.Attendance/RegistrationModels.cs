using AttendanceMonitoring.AcademicStructure.Data;
using AttendanceMonitoring.Attendance.Data;

namespace AttendanceMonitoring.Attendance
{
    // one value per registration result, each has a screen (figure 4, figure 6b)
    public enum RegistrationOutcome
    {
        Recorded,
        CodeNotAccepted,
        AlreadyRegistered,
        NotInSession,
        SessionNotOpen
    }

    // the session the student is in now (figure 6a), shows that extra time applies, never why
    public sealed record OpenRegistration(Session Session, AttendanceStatus Status, bool HasExtraTime);

    public sealed record RegistrationResult(RegistrationOutcome Outcome, AttendanceRecord? Record = null);

    // what the tutor's screen shows: the code, seconds until it changes and the live count
    public sealed record CodeDisplay(string Code, int SecondsLeft, int Registered, int Expected);

    // a session with its module title, for screens that name the module
    public sealed record SessionWithModule(Session Session, string ModuleTitle, string ModuleCode);
}
