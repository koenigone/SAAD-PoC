using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AttendanceMonitoring.AnalyticsReporting;
using AttendanceMonitoring.Attendance;
using Npgsql;
using static AttendanceMonitoring.Tests.PocApiFactory;

namespace AttendanceMonitoring.Tests;

/// <summary>FR03 end to end (Figure 7): API → Analytics → Attendance + Academic Structure → PostgreSQL seed data.</summary>
[Collection(DatabaseCollection.Name)]
public class MyAttendanceEndpointTests(PocApiFactory factory) : IClassFixture<PocApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static readonly string Url = $"/me/modules/{SeededModule}/attendance";

    [Fact]
    public async Task Ben_sees_2_of_5_counted_sessions_and_is_not_compliant()
    {
        await ResetOpenWeek(Users.Ben);
        var view = await GetViewAsync(Users.Ben);

        // Weeks 1-5 are seeded; the open week 6 only has a Not recorded entry once the Worker has prepared it.
        Assert.Equal(
            [AttendanceStatus.Present, AttendanceStatus.Absent, AttendanceStatus.Absent, AttendanceStatus.LeftEarly, AttendanceStatus.Absent],
            view.Sessions.Where(s => s.TeachingWeek <= 5).Select(s => s.Status));
        Assert.Equal((2, 5, 40, false), (view.Summary.Attended, view.Summary.Counted, view.Summary.Percentage, view.Summary.IsCompliant));
    }

    [Fact]
    public async Task Chloe_authorised_absence_is_left_out()
    {
        await ResetOpenWeek(Users.Chloe);
        var view = await GetViewAsync(Users.Chloe);

        Assert.Equal((4, 4, 1, 100, true),
            (view.Summary.Attended, view.Summary.Counted, view.Summary.AuthorisedAbsences, view.Summary.Percentage, view.Summary.IsCompliant));
    }

    [Fact]
    public async Task A_module_the_student_is_not_on_gets_403() =>
        Assert.Equal(HttpStatusCode.Forbidden,
            (await factory.ClientFor(Users.Ben).GetAsync($"/me/modules/{Guid.NewGuid()}/attendance")).StatusCode);

    [Fact]
    public async Task No_token_gets_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.ClientFor(null).GetAsync(Url)).StatusCode);

    [Fact]
    public async Task A_tutor_gets_403_because_staff_views_are_design_only() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.ClientFor(Users.TutorSam).GetAsync(Url)).StatusCode);

    /// <summary>Arrange the seed state: a manual or browser-test run may have registered the student for the open week 6.</summary>
    private static async Task ResetOpenWeek(Guid student)
    {
        await using var connection = new NpgsqlConnection(TestData.ConnectionString);
        await connection.OpenAsync();
        await new NpgsqlCommand(
            $"UPDATE attendance.attendance_records SET status = 'NotRecorded', recorded_at = NULL WHERE student_id = '{student}' AND session_id = '{OpenSession}'",
            connection).ExecuteNonQueryAsync();
    }

    private async Task<ModuleAttendanceView> GetViewAsync(Guid student)
    {
        var response = await factory.ClientFor(student).GetAsync(Url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ModuleAttendanceView>(Json))!;
    }
}
