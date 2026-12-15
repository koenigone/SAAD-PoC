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

    private SessionLifecycleJob NewJob() => ActivatorUtilities.CreateInstance<SessionLifecycleJob>(factory.Services);
}
