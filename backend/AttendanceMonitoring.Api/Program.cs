using System.Text.Json.Serialization;
using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.AnalyticsReporting;
using AttendanceMonitoring.Api.Database;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.IdentityAccess;
using System.Threading.RateLimiting;
using AttendanceMonitoring.Api;
using AttendanceMonitoring.Api.Controllers;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var connectionString = builder.Configuration.GetConnectionString("AttendanceDb")
    ?? throw new InvalidOperationException(
        "Connection string 'AttendanceDb' is missing. Set it with dotnet user-secrets (see README).");

// One schema per data-owning module (ADR02). Analytics & Reporting owns no tables.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddIdentityAccessModule(connectionString);
builder.Services.AddAcademicStructureModule(connectionString);
builder.Services.AddAttendanceModule(connectionString,
    Path.GetFullPath(builder.Configuration["DataProtection:KeysFolder"] ?? "keys", builder.Environment.ContentRootPath));
builder.Services.AddAnalyticsReportingModule();

// Sign-in (ADR04): OpenID Connect access tokens from Keycloak, standing in for the University Identity Provider.
// No or invalid token: 401 before any controller runs.
builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Authentication:Authority"];
    options.Audience = builder.Configuration["Authentication:Audience"];
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.MapInboundClaims = false;
    // Failed sign-ins are logged with the reason only, never the token (Table 6).
    options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Security")
                .LogWarning("Sign-in token rejected: {Reason}", context.Exception.GetType().Name);
            return Task.CompletedTask;
        },
    };
});

// Denied by default (ADR05, Table 6): every endpoint needs a signed-in user unless it opts out.
// Who may do what inside that is decided by IAccessPolicy in the services.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Five Register calls a minute per student on each API instance; the sixth gets 429 (Figure 6b note 2, Table 6).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, _) =>
    {
        context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Security")
            .LogWarning("Register rate limit reached for user {UserId}", context.HttpContext.User.GetUserId());
        return ValueTask.CompletedTask;
    };
    options.AddPolicy(AttendanceController.RegisterRateLimit, context =>
        RateLimitPartition.GetFixedWindowLimiter(context.User.GetUserId(), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
});

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCorsPolicy, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Errors: always a ProblemDetails body, never a stack trace (Table 6), in every environment.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    await DevelopmentDatabase.MigrateAndSeedAsync(app, connectionString);
}

app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseMiddleware<AccessLogging>();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();
