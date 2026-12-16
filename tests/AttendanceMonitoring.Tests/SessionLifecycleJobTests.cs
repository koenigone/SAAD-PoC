using AttendanceMonitoring.Attendance;
using Microsoft.Extensions.DependencyInjection;

namespace AttendanceMonitoring.Tests;

/// <summary>Figure 8 against the real database, with the clock set far ahead so only the test session is in range.</summary>
[Collection(DatabaseCollection.Name)]
public class SessionLifecycleJobTests(PocApiFactory factory) : IClassFixture<PocApiFactory>
{
    private static readonly DateTime Now = new(2031, 3, 10, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Prepares_one_NotRecorded_entry_per_student_and_adds_nothing_when_run_again()
    {
        await using var data = await TestData.CreateAsync(Now.AddHours(20), Now.AddHours(22));
        var job = NewJob();

        await job.Run(Now);  // 24-hour pass picks the session up
        await job.Run(Now);  // repeated run
        await NewJob().Run(Now); // overlapping run from a fresh start

        var entries = await data.EntriesAsync();
        Assert.Equal(3, entries.Count);
        Assert.All(entries, e => Assert.Equal("NotRecorded", e.Status));
    }

    [Fact]
    public async Task Finalising_marks_only_NotRecorded_entries_Absent_and_keeps_recorded_ones()
    {
        await using var data = await TestData.CreateAsync(Now.AddHours(1), Now.AddHours(2));
        var job = NewJob();
        await job.Run(Now);
        await data.SetStatusAsync(data.Students[0], "Present");
        await data.SetStatusAsync(data.Students[1], "AuthorisedAbsence");

        await job.Run(Now.AddHours(3)); // the session has ended since the last run
        await job.Run(Now.AddHours(3)); // safe to repeat

        var byStudent = (await data.EntriesAsync()).ToDictionary(e => e.StudentId, e => e.Status);
        Assert.Equal("Present", byStudent[data.Students[0]]);
        Assert.Equal("AuthorisedAbsence", byStudent[data.Students[1]]);
        Assert.Equal("Absent", byStudent[data.Students[2]]);
    }

    [Fact]
    public async Task A_session_moved_to_now_after_the_Workers_run_is_prepared_when_the_API_seeds()
    {
        var job = NewJob();
        await job.Run(Now); // the Worker's first run, before the session is in place

        // The development seed then moves a session so that it started 10 minutes ago.
        await using var data = await TestData.CreateAsync(Now.AddMinutes(-10), Now.AddMinutes(50));

        await job.Run(Now.AddMinutes(1)); // the next run only looks ahead from its last run, so it misses it
        Assert.Empty(await data.EntriesAsync());

        await NewJob().PrepareSessionsInProgress(Now.AddMinutes(1)); // what the API now does after seeding
        await NewJob().PrepareSessionsInProgress(Now.AddMinutes(1)); // safe to repeat

        var entries = await data.EntriesAsync();
        Assert.Equal(3, entries.Count);
        Assert.All(entries, e => Assert.Equal("NotRecorded", e.Status));
        Assert.True(await data.HasCodeAsync());
    }

    [Fact]
    public async Task After_the_API_starts_the_seeded_class_in_progress_has_its_code()
    {
        // The factory started the API in Development, which seeds and then prepares the class in progress.
        var tutor = factory.ClientFor(PocApiFactory.Users.TutorSam);
        var response = await tutor.GetAsync($"/attendance/sessions/{PocApiFactory.OpenSession}/code");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }

    private SessionLifecycleJob NewJob() => ActivatorUtilities.CreateInstance<SessionLifecycleJob>(factory.Services);
}
