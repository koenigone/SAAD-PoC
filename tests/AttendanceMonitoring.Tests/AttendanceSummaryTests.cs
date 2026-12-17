using AttendanceMonitoring.AnalyticsReporting;
using AttendanceMonitoring.Attendance;
using static AttendanceMonitoring.Attendance.AttendanceStatus;

namespace AttendanceMonitoring.Tests;

/// <summary>BR14 and BR18 to BR20, as applied by AnalyticsService.BuildSummary and CountsAsAttended.</summary>
public class AttendanceSummaryTests
{
    [Theory]
    [InlineData(Present, true)]
    [InlineData(LateArrival, true)]
    [InlineData(LeftEarly, true)]
    [InlineData(Absent, false)]
    [InlineData(AuthorisedAbsence, false)]
    [InlineData(NotRecorded, false)]
    public void CountsAsAttended_follows_BR19(AttendanceStatus status, bool expected) =>
        Assert.Equal(expected, AnalyticsService.CountsAsAttended(status));

    [Fact]
    public void Authorised_absence_and_not_recorded_are_left_out_of_the_count()
    {
        var summary = AnalyticsService.BuildSummary(Rows(Present, Absent, AuthorisedAbsence, NotRecorded));

        Assert.Equal(1, summary.Attended);
        Assert.Equal(2, summary.Counted);
        Assert.Equal(1, summary.AuthorisedAbsences);
        Assert.Equal(50, summary.Percentage);
    }

    [Fact]
    public void Exactly_75_percent_is_compliant()
    {
        var summary = AnalyticsService.BuildSummary(Rows(Present, Present, LateArrival, Absent));

        Assert.Equal(75, summary.Percentage);
        Assert.True(summary.IsCompliant);
    }

    [Fact]
    public void Just_under_75_percent_is_not_compliant_and_is_not_rounded_up()
    {
        // 74 of 99 = 74.7%
        var statuses = Enumerable.Repeat(Present, 74).Concat(Enumerable.Repeat(Absent, 25)).ToArray();

        var summary = AnalyticsService.BuildSummary(Rows(statuses));

        Assert.Equal(74, summary.Percentage);
        Assert.False(summary.IsCompliant);
    }

    [Fact]
    public void With_nothing_counted_yet_no_percentage_or_compliance_is_shown()
    {
        var summary = AnalyticsService.BuildSummary(Rows(NotRecorded));

        Assert.Equal(0, summary.Counted);
        Assert.Null(summary.Percentage);
        Assert.Null(summary.IsCompliant);
    }

    private static List<SessionAttendanceRow> Rows(params AttendanceStatus[] statuses) =>
        statuses.Select((status, i) => new SessionAttendanceRow(Guid.NewGuid(), "Practical", i + 1, DateTime.UtcNow, status)).ToList();
}
