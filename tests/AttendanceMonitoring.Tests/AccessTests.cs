using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AttendanceMonitoring.IdentityAccess;
using Microsoft.Extensions.DependencyInjection;
using static AttendanceMonitoring.Tests.PocApiFactory;

namespace AttendanceMonitoring.Tests;

/// <summary>Sign-in and access (ADR04, ADR05, Table 7) against the seeded roles and timetable.</summary>
[Collection(DatabaseCollection.Name)]
public class AccessTests(PocApiFactory factory) : IClassFixture<PocApiFactory>
{
    [Fact]
    public async Task Every_endpoint_needs_sign_in_by_default()
    {
        var anonymous = factory.ClientFor(null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/no-such-endpoint")).StatusCode);
    }

    [Fact]
    public async Task An_invalid_token_gets_401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "not-a-user-id");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task Me_shows_the_signed_in_user_and_roles()
    {
        var profile = await factory.ClientFor(Users.TutorSam).GetFromJsonAsync<UserProfileDto>("/me");

        Assert.Equal("E2000001", profile!.UniversityId);
        Assert.Equal(["Tutor"], profile.Roles);
    }

    [Fact]
    public async Task A_signed_in_user_unknown_to_the_system_gets_403() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.ClientFor(Users.Unknown).GetAsync("/me")).StatusCode);

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000102", true)]  // Ben, enrolled student
    [InlineData("00000000-0000-0000-0000-000000000201", false)] // tutor, not a student
    [InlineData("99999999-9999-9999-9999-999999999999", false)] // unknown user
    public async Task CanRegisterFor_only_enrolled_students(string userId, bool expected) =>
        Assert.Equal(expected, await Policy(p => p.CanRegisterFor(Guid.Parse(userId), OpenSession)));

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000201", true)]  // Sam teaches it
    [InlineData("00000000-0000-0000-0000-000000000202", false)] // Lee is a tutor but does not teach it
    [InlineData("00000000-0000-0000-0000-000000000102", false)] // student
    public async Task CanDisplayCode_only_for_the_tutor_who_teaches_it(string userId, bool expected) =>
        Assert.Equal(expected, await Policy(p => p.CanDisplayCode(Guid.Parse(userId), OpenSession)));

    [Fact]
    public async Task A_student_cannot_view_another_students_attendance() =>
        Assert.False(await Policy(p => p.CanViewAttendanceOf(Users.Ben, Users.Chloe)));

    private async Task<bool> Policy(Func<IAccessPolicy, Task<bool>> question)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await question(scope.ServiceProvider.GetRequiredService<IAccessPolicy>());
    }

    private sealed record UserProfileDto(Guid Id, string UniversityId, string DisplayName, string[] Roles);
}
