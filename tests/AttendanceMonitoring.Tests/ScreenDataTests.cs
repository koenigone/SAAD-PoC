using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using static AttendanceMonitoring.Tests.PocApiFactory;

namespace AttendanceMonitoring.Tests;

/// <summary>The data the Figma screens need that the first API did not give: module list, next class, tutor's current session.</summary>
[Collection(DatabaseCollection.Name)]
public class ScreenDataTests(PocApiFactory factory) : IClassFixture<PocApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static readonly Guid WeekSeven = Guid.Parse("00000000-0000-0000-0000-000000000507");

    [Fact]
    public async Task A_student_gets_their_own_modules_by_title()
    {
        var modules = await factory.ClientFor(Users.Ben).GetFromJsonAsync<List<ModuleDto>>("/me/modules", Json);

        var module = Assert.Single(modules!);
        Assert.Equal((SeededModule, "SAAD5001", "Software Architecture and Design"), (module.Id, module.ModuleCode, module.Title));
    }

    [Fact]
    public async Task Staff_and_anonymous_users_cannot_list_modules()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.ClientFor(Users.TutorSam).GetAsync("/me/modules")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.ClientFor(null).GetAsync("/me/modules")).StatusCode);
    }

    [Fact]
    public async Task The_next_class_is_the_students_next_session_with_its_module_title()
    {
        var next = await factory.ClientFor(Users.Ben).GetFromJsonAsync<SessionWithModuleDto>("/me/sessions/next", Json);

        Assert.Equal((WeekSeven, "Software Architecture and Design"), (next!.Session.Id, next.ModuleTitle));
        Assert.True(next.Session.StartsAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Only_students_get_a_next_class()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.ClientFor(Users.TutorSam).GetAsync("/me/sessions/next")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.ClientFor(null).GetAsync("/me/sessions/next")).StatusCode);
    }

    [Fact]
    public async Task The_tutor_gets_the_session_they_are_teaching_now()
    {
        var current = await factory.ClientFor(Users.TutorSam).GetFromJsonAsync<SessionWithModuleDto>("/attendance/sessions/current", Json);

        Assert.Equal((OpenSession, "Software Architecture and Design"), (current!.Session.Id, current.ModuleTitle));
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000202")] // Lee teaches nothing
    [InlineData("00000000-0000-0000-0000-000000000102")] // Ben is a student
    public async Task Anyone_not_teaching_now_gets_204(string userId) =>
        Assert.Equal(HttpStatusCode.NoContent,
            (await factory.ClientFor(Guid.Parse(userId)).GetAsync("/attendance/sessions/current")).StatusCode);

    [Fact]
    public async Task Session_titles_read_as_in_the_wireframes()
    {
        var view = await factory.ClientFor(Users.Ben).GetFromJsonAsync<JsonElement>($"/me/modules/{SeededModule}/attendance", Json);

        Assert.Equal("Practical - Group A", view.GetProperty("sessions")[0].GetProperty("title").GetString());
    }

    private sealed record ModuleDto(Guid Id, string ModuleCode, string Title);
    private sealed record SessionDto(Guid Id, DateTime StartsAt);
    private sealed record SessionWithModuleDto(SessionDto Session, string ModuleTitle);
}
