using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.Attendance.Data;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using static AttendanceMonitoring.Tests.PocApiFactory;

namespace AttendanceMonitoring.Tests;

/// <summary>Clear error responses without stack traces, and logs without codes, tokens or personal details (Table 6).</summary>
[Collection(DatabaseCollection.Name)]
public class ErrorAndLoggingTests(PocApiFactory factory) : IClassFixture<PocApiFactory>
{
    [Fact]
    public async Task An_unexpected_error_returns_ProblemDetails_without_a_stack_trace()
    {
        var client = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
                s.AddScoped<IAttendanceService, ThrowingAttendanceService>()))
            .CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Test", Users.Ben.ToString());

        var response = await client.GetAsync("/attendance/open");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("secret detail", body);
        Assert.DoesNotContain("   at ", body);
        Assert.DoesNotContain(nameof(ThrowingAttendanceService), body);
    }

    [Fact]
    public async Task Refusals_and_bad_input_return_ProblemDetails()
    {
        var unknownRoute = await factory.ClientFor(Users.Ben).GetAsync("/no-such-endpoint");
        var missingCode = await factory.ClientFor(Users.Ben).PostAsJsonAsync("/attendance", new { SessionId = OpenSession });
        var forbidden = await factory.ClientFor(Users.TutorLee).GetAsync($"/attendance/sessions/{OpenSession}/code");

        Assert.Equal(HttpStatusCode.NotFound, unknownRoute.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missingCode.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.All([unknownRoute, missingCode, forbidden],
            r => Assert.Equal("application/problem+json", r.Content.Headers.ContentType?.MediaType));
    }

    [Fact]
    public async Task Logs_never_contain_the_code_the_token_or_personal_details()
    {
        var logs = new ConcurrentQueue<string>();
        var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ILoggerProvider>(new ListLoggerProvider(logs))));
        var now = DateTime.UtcNow;
        await using var data = await TestData.CreateAsync(now.AddMinutes(-10), now.AddMinutes(50));
        await ActivatorUtilities.CreateInstance<SessionLifecycleJob>(app.Services).Run(now);
        string code;
        await using (var scope = app.Services.CreateAsyncScope())
        {
            code = (await scope.ServiceProvider.GetRequiredService<AttendanceDbContext>().SessionCodes
                .SingleAsync(c => c.SessionId == data.SessionId)).CodeAt(DateTime.UtcNow);
        }

        var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Test", data.Students[0].ToString());
        for (var i = 0; i < 6; i++)
        {
            await client.PostAsJsonAsync("/attendance", new { data.SessionId, Code = code }); // recorded, then 409s, then 429
        }
        var tutorClient = app.CreateClient();
        tutorClient.DefaultRequestHeaders.Authorization = new("Test", Users.TutorSam.ToString());
        await tutorClient.GetAsync($"/attendance/sessions/{data.SessionId}/code");
        await app.CreateClient().GetAsync("/me"); // 401

        var all = string.Join('\n', logs);
        Assert.Contains("Register rate limit reached", all);
        Assert.Contains("Access refused with 401", all);
        Assert.DoesNotContain(code, all);
        Assert.DoesNotContain("Test " + data.Students[0], all);
        Assert.DoesNotContain("Dr Sam Patel", all);
        Assert.DoesNotContain("sam.patel@", all);
    }

    private sealed class ThrowingAttendanceService : IAttendanceService
    {
        public Task<OpenRegistration?> GetOpenRegistration(Guid studentId, DateTime now, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("secret detail");
        public Task<RegistrationResult?> RegisterWithCode(Guid studentId, Guid sessionId, string code, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("secret detail");
        public Task<CodeDisplay?> GetCodeDisplay(Guid tutorId, Guid sessionId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("secret detail");
        public Task<NextSessionResult?> GetNextSession(Guid studentId, DateTime now, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("secret detail");
        public Task<SessionWithModule?> GetCurrentTeachingSession(Guid tutorId, DateTime now, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("secret detail");
    }

    private sealed class ListLoggerProvider(ConcurrentQueue<string> logs) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new ListLogger(logs);
        public void Dispose() { }

        private sealed class ListLogger(ConcurrentQueue<string> logs) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                logs.Enqueue(formatter(state, exception) + exception);
        }
    }
}
