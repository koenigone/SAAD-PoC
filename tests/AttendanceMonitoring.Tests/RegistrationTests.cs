using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.Attendance.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AttendanceMonitoring.Tests.PocApiFactory;

namespace AttendanceMonitoring.Tests;

/// <summary>FR02 through the API against the real database: Figure 6a, Figure 6b and the tutor's code screen.</summary>
[Collection(DatabaseCollection.Name)]
public class RegistrationTests(PocApiFactory factory) : IClassFixture<PocApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    // ---- Figure 6a: open the Register screen ----

    [Fact]
    public async Task Open_returns_the_session_in_progress_and_says_when_extra_time_applies()
    {
        await using var data = await OpenSessionAsync();

        var plain = await factory.ClientFor(data.Students[0]).GetFromJsonAsync<OpenDto>("/attendance/open", Json);
        var withContract = await factory.ClientFor(data.Students[2]).GetFromJsonAsync<OpenDto>("/attendance/open", Json);

        Assert.Equal((data.SessionId, "NotRecorded", false), (plain!.Session.Id, plain.Status, plain.HasExtraTime));
        Assert.True(withContract!.HasExtraTime);
    }

    [Fact]
    public async Task Open_returns_204_when_there_is_nothing_to_register() =>
        Assert.Equal(HttpStatusCode.NoContent, (await factory.ClientFor(Users.TutorLee).GetAsync("/attendance/open")).StatusCode);

    // ---- Figure 6b: register ----

    [Fact]
    public async Task A_valid_code_records_Present_once_with_the_time()
    {
        await using var data = await OpenSessionAsync();

        var (status, result) = await RegisterAsync(data.Students[0], data.SessionId, await CurrentCodeAsync(data.SessionId));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(RegistrationOutcome.Recorded, result.Outcome);
        Assert.Equal(AttendanceStatus.Present, result.Record!.Status);
        Assert.NotNull(result.Record.RecordedAt);
        Assert.Equal("Present", (await data.EntriesAsync()).Single(e => e.StudentId == data.Students[0]).Status);
    }

    [Fact]
    public async Task Registering_again_gets_409_AlreadyRegistered_and_changes_nothing()
    {
        await using var data = await OpenSessionAsync();
        var code = await CurrentCodeAsync(data.SessionId);
        var (_, first) = await RegisterAsync(data.Students[0], data.SessionId, code);

        var (status, second) = await RegisterAsync(data.Students[0], data.SessionId, code);

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(RegistrationOutcome.AlreadyRegistered, second.Outcome);
        Assert.Equal(first.Record!.RecordedAt, second.Record!.RecordedAt);
    }

    [Fact]
    public async Task A_wrong_code_gets_422_and_changes_nothing()
    {
        await using var data = await OpenSessionAsync();
        var wrong = (int.Parse(await CurrentCodeAsync(data.SessionId)) + 1) % 1_000_000;

        var (status, result) = await RegisterAsync(data.Students[0], data.SessionId, wrong.ToString("D6"));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, RegistrationOutcome.CodeNotAccepted), (status, result.Outcome));
        Assert.Equal("NotRecorded", (await data.EntriesAsync()).Single(e => e.StudentId == data.Students[0]).Status);
    }

    [Fact]
    public async Task An_expired_code_gets_422_but_a_Learning_Contract_student_still_has_time()
    {
        await using var data = await OpenSessionAsync();
        var twoStepsOld = await CodeAtAsync(data.SessionId, DateTime.UtcNow.AddSeconds(-60)); // older than current + previous
        var fourStepsOld = await CodeAtAsync(data.SessionId, DateTime.UtcNow.AddSeconds(-120));

        var (plainStatus, _) = await RegisterAsync(data.Students[0], data.SessionId, twoStepsOld);
        var (tooOldStatus, _) = await RegisterAsync(data.Students[2], data.SessionId, fourStepsOld); // 2 extra steps reach 3 back
        var (contractStatus, contractResult) = await RegisterAsync(data.Students[2], data.SessionId, twoStepsOld);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, plainStatus);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooOldStatus);
        Assert.Equal((HttpStatusCode.OK, RegistrationOutcome.Recorded), (contractStatus, contractResult.Outcome));
    }

    [Fact]
    public async Task A_session_that_has_ended_gets_409_SessionNotOpen()
    {
        await using var data = await TestData.CreateAsync(DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1));
        await NewJob().Run(DateTime.UtcNow.AddHours(-3)); // prepared before it started
        var code = await CurrentCodeAsync(data.SessionId);

        var (status, result) = await RegisterAsync(data.Students[0], data.SessionId, code);

        Assert.Equal((HttpStatusCode.Conflict, RegistrationOutcome.SessionNotOpen), (status, result.Outcome));
    }

    [Fact]
    public async Task A_student_enrolled_after_preparation_gets_409_NotInSession()
    {
        await using var data = await OpenSessionAsync();
        var late = await data.EnrolLateStudentAsync();

        var (status, result) = await RegisterAsync(late, data.SessionId, await CurrentCodeAsync(data.SessionId));

        Assert.Equal((HttpStatusCode.Conflict, RegistrationOutcome.NotInSession), (status, result.Outcome));
    }

    [Fact]
    public async Task Someone_who_is_not_on_the_module_gets_403_and_nothing_is_read_or_written()
    {
        await using var data = await OpenSessionAsync();
        var code = await CurrentCodeAsync(data.SessionId);

        var asOtherStudent = await factory.ClientFor(Users.Ben).PostAsJsonAsync("/attendance", new { data.SessionId, code });
        var asTutor = await factory.ClientFor(Users.TutorSam).PostAsJsonAsync("/attendance", new { data.SessionId, code });

        Assert.Equal(HttpStatusCode.Forbidden, asOtherStudent.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asTutor.StatusCode);
        Assert.All(await data.EntriesAsync(), e => Assert.Equal("NotRecorded", e.Status));
    }

    [Fact]
    public async Task Without_a_token_register_gets_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.ClientFor(null).PostAsJsonAsync("/attendance", new { SessionId = OpenSession, Code = "123456" })).StatusCode);

    [Fact]
    public async Task The_sixth_attempt_in_a_minute_gets_429_before_anything_runs()
    {
        await using var data = await OpenSessionAsync();
        var client = factory.ClientFor(data.Students[1]);
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
        {
            statuses.Add((await client.PostAsJsonAsync("/attendance", new { data.SessionId, Code = "000000" })).StatusCode);
        }
        var valid = await CurrentCodeAsync(data.SessionId);

        var sixth = await client.PostAsJsonAsync("/attendance", new { data.SessionId, Code = valid });

        Assert.DoesNotContain(HttpStatusCode.TooManyRequests, statuses);
        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.Equal("NotRecorded", (await data.EntriesAsync()).Single(e => e.StudentId == data.Students[1]).Status);
    }

    [Fact]
    public async Task Two_requests_at_the_same_time_record_attendance_only_once()
    {
        await using var data = await OpenSessionAsync();
        var code = await CurrentCodeAsync(data.SessionId);

        // Two clients for the same student, sent together (a double tap on two devices).
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RegisterAsync(data.Students[0], data.SessionId, code)));

        Assert.Equal(1, results.Count(r => r.Result.Outcome == RegistrationOutcome.Recorded));
        Assert.Equal(4, results.Count(r => r.Result.Outcome == RegistrationOutcome.AlreadyRegistered));
        Assert.Single(results.Select(r => r.Result.Record!.RecordedAt).Distinct());
    }

    [Fact]
    public async Task The_service_alone_also_records_only_once_under_concurrency()
    {
        await using var data = await OpenSessionAsync();
        var code = await CurrentCodeAsync(data.SessionId);

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IAttendanceService>();
            return (await service.RegisterWithCode(data.Students[0], data.SessionId, code))!.Outcome;
        }));

        Assert.Equal(1, outcomes.Count(o => o == RegistrationOutcome.Recorded));
        Assert.All(outcomes.Where(o => o != RegistrationOutcome.Recorded), o => Assert.Equal(RegistrationOutcome.AlreadyRegistered, o));
    }

    // ---- Tutor code display ----

    [Fact]
    public async Task The_tutor_who_teaches_sees_the_code_time_left_and_live_count()
    {
        await using var data = await OpenSessionAsync();
        await RegisterAsync(data.Students[0], data.SessionId, await CurrentCodeAsync(data.SessionId));

        var display = await factory.ClientFor(Users.TutorSam)
            .GetFromJsonAsync<CodeDisplay>($"/attendance/sessions/{data.SessionId}/code", Json);

        Assert.Matches("^[0-9]{6}$", display!.Code);
        Assert.InRange(display.SecondsLeft, 1, 30);
        Assert.Equal((1, 3), (display.Registered, display.Expected));
    }

    [Fact]
    public async Task Anyone_else_gets_403_for_the_code()
    {
        await using var data = await OpenSessionAsync();
        var url = $"/attendance/sessions/{data.SessionId}/code";

        Assert.Equal(HttpStatusCode.Forbidden, (await factory.ClientFor(Users.TutorLee).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.ClientFor(data.Students[0]).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.ClientFor(null).GetAsync(url)).StatusCode);
    }

    // ---- helpers ----

    private async Task<TestData> OpenSessionAsync()
    {
        var now = DateTime.UtcNow;
        var data = await TestData.CreateAsync(now.AddMinutes(-10), now.AddMinutes(50));
        await NewJob().Run(now); // the 15-minute pass picks up a session that started in the last day
        return data;
    }

    private async Task<(HttpStatusCode Status, RegistrationResultDto Result)> RegisterAsync(Guid student, Guid sessionId, string code)
    {
        var response = await factory.ClientFor(student).PostAsJsonAsync("/attendance", new { sessionId, code });
        return (response.StatusCode, (await response.Content.ReadFromJsonAsync<RegistrationResultDto>(Json))!);
    }

    private Task<string> CurrentCodeAsync(Guid sessionId) => CodeAtAsync(sessionId, DateTime.UtcNow);

    private async Task<string> CodeAtAsync(Guid sessionId, DateTime at)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
        return (await db.SessionCodes.SingleAsync(c => c.SessionId == sessionId)).CodeAt(at);
    }

    private SessionLifecycleJob NewJob() => ActivatorUtilities.CreateInstance<SessionLifecycleJob>(factory.Services);

    private sealed record SessionDto(Guid Id);
    private sealed record OpenDto(SessionDto Session, string Status, bool HasExtraTime);
    private sealed record RecordDto(AttendanceStatus Status, DateTime? RecordedAt);
    private sealed record RegistrationResultDto(RegistrationOutcome Outcome, RecordDto? Record);
}
