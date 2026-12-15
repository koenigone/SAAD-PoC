using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.IdentityAccess;
using AttendanceMonitoring.Worker;

// Background Worker (Figure 2): runs SessionLifecycleJob every minute, away from user requests (NFR02).
var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("AttendanceDb")
    ?? throw new InvalidOperationException(
        "Connection string 'AttendanceDb' is missing. Set it with dotnet user-secrets (see README).");

builder.Services.AddSingleton(TimeProvider.System);
// The Attendance module's services depend on IAccessPolicy, so the Worker registers Identity & Access too.
builder.Services.AddIdentityAccessModule(connectionString);
builder.Services.AddAcademicStructureModule(connectionString);
builder.Services.AddAttendanceModule(connectionString,
    Path.GetFullPath(builder.Configuration["DataProtection:KeysFolder"] ?? "keys", builder.Environment.ContentRootPath));
builder.Services.AddHostedService<SessionLifecycleTimer>();

builder.Build().Run();
