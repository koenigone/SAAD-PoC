using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.AnalyticsReporting;
using AttendanceMonitoring.Api;
using AttendanceMonitoring.Api.Controllers;
using AttendanceMonitoring.Api.Database;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.IdentityAccess;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "Frontend";
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
string connectionString = builder.Configuration.GetConnectionString("AttendanceDb")
    ?? throw new InvalidOperationException(
        "Connection string 'AttendanceDb' is missing. Set it with dotnet user-secrets (see README).");

// MODULES
// one schema per data owning module (ADR02), analytics and reporting owns no tables
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddIdentityAccessModule(connectionString);
builder.Services.AddAcademicStructureModule(connectionString);
builder.Services.AddAttendanceModule(connectionString,
    Path.GetFullPath(builder.Configuration["DataProtection:KeysFolder"] ?? "keys", builder.Environment.ContentRootPath));
builder.Services.AddAnalyticsReportingModule();

// SIGN IN
// openid connect access tokens from keycloak, standing in for the university identity provider (ADR04)
// no or invalid token: 401 before any controller runs
builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Authentication:Authority"];
    options.Audience = builder.Configuration["Authentication:Audience"];
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.MapInboundClaims = false;

    // failed sign ins are logged with the reason only, never the token (table 6)
    options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Security")
                .LogWarning("Sign-in token rejected: {Reason}", context.Exception.GetType().Name);
            return Task.CompletedTask;
        }
    };
});

// ACCESS
// denied by default (ADR05, table 6): every endpoint needs a signed in user unless it opts out
// who may do what inside that is decided by IAccessPolicy in the services
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// RATE LIMIT
// five register calls a minute per student on each api instance, the sixth gets 429 (figure 6b note 2, table 6)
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
            QueueLimit = 0
        }));
});

// API
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCorsPolicy, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// errors: always a ProblemDetails body, never a stack trace (table 6), in every environment
app.UseExceptionHandler();
app.UseStatusCodePages();

// development only: openapi document, migrations and seed data
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    await DevelopmentDatabase.MigrateAndSeedAsync(app, connectionString);
}

// REQUEST PIPELINE (order matters)
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseMiddleware<AccessLogging>();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();
