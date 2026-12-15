using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AttendanceMonitoring.AnalyticsReporting;
using AttendanceMonitoring.Attendance;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AttendanceMonitoring.Tests;

/// <summary>FR03 end to end: API → Analytics → Attendance + Academic Structure → PostgreSQL seed data.</summary>
[Collection(DatabaseCollection.Name)]
public class MyAttendanceEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string SeededModule = "00000000-0000-0000-0000-000000000401";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    [Fact]
    public async Task Ben_sees_2_of_5_counted_sessions_and_is_not_compliant()
    {
        var view = await GetAsync(factory, "00000000-0000-0000-0000-000000000102");

        // Weeks 1-5 are seeded; the open week 6 only has a Not recorded entry once the Worker has prepared it.
        Assert.Equal(
            [AttendanceStatus.Present, AttendanceStatus.Absent, AttendanceStatus.Absent, AttendanceStatus.LeftEarly, AttendanceStatus.Absent],
            view.Sessions.Where(s => s.TeachingWeek <= 5).Select(s => s.Status));
        Assert.Equal((2, 5, 40, false), (view.Summary.Attended, view.Summary.Counted, view.Summary.Percentage, view.Summary.IsCompliant));
    }

    [Fact]
    public async Task Chloe_authorised_absence_is_left_out()
    {
        var view = await GetAsync(factory, "00000000-0000-0000-0000-000000000103");

        Assert.Equal((4, 4, 1, 100, true),
            (view.Summary.Attended, view.Summary.Counted, view.Summary.AuthorisedAbsences, view.Summary.Percentage, view.Summary.IsCompliant));
    }

    private static async Task<ModuleAttendanceView> GetAsync(WebApplicationFactory<Program> factory, string signedInStudent)
    {
        var client = factory.WithWebHostBuilder(b => b.UseSetting("DevelopmentSignIn:UserId", signedInStudent)).CreateClient();
        var response = await client.GetAsync($"/api/my-attendance/{SeededModule}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ModuleAttendanceView>(Json))!;
    }
}
