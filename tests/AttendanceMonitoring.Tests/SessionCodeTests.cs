using AttendanceMonitoring.Attendance.Data;

namespace AttendanceMonitoring.Tests;

/// <summary>Rotating 6-digit codes (ADR06) worked out as in RFC 6238.</summary>
public class SessionCodeTests
{
    // RFC 6238 appendix B test secret (SHA-1); the RFC's 8-digit codes end in these 6 digits.
    private static readonly SessionCode Rfc = new() { Secret = "12345678901234567890"u8.ToArray(), StepSeconds = 30 };
    private static readonly DateTime T0 = DateTime.UnixEpoch;

    [Theory]
    [InlineData(59, "287082")]          // RFC: 94287082
    [InlineData(1111111109, "081804")]  // RFC: 07081804
    [InlineData(1234567890, "005924")]  // RFC: 89005924
    public void CodeAt_matches_the_RFC_6238_test_vectors(long unixSeconds, string expected) =>
        Assert.Equal(expected, Rfc.CodeAt(T0.AddSeconds(unixSeconds)));

    [Fact]
    public void The_code_changes_every_30_seconds_and_says_how_long_is_left()
    {
        var now = T0.AddSeconds(1_800_000_010); // 10 s into a step
        Assert.Equal(20, Rfc.SecondsLeft(now));
        Assert.Equal(Rfc.CodeAt(now), Rfc.CodeAt(now.AddSeconds(19)));
        Assert.NotEqual(Rfc.CodeAt(now), Rfc.CodeAt(now.AddSeconds(20)));
    }

    [Fact]
    public void The_current_and_previous_code_are_accepted_so_a_code_lasts_about_a_minute()
    {
        var shown = T0.AddSeconds(1_800_000_000);
        var code = Rfc.CodeAt(shown);

        Assert.True(Rfc.Accepts(code, shown.AddSeconds(29), extraSteps: 0));   // same step
        Assert.True(Rfc.Accepts(code, shown.AddSeconds(59), extraSteps: 0));   // next step: previous code
        Assert.False(Rfc.Accepts(code, shown.AddSeconds(60), extraSteps: 0));  // two steps later: expired
    }

    [Theory]
    [InlineData(1, 89, true)]
    [InlineData(1, 90, false)]
    [InlineData(4, 179, true)]
    [InlineData(4, 180, false)]
    public void Learning_Contract_extra_steps_add_30_seconds_each(int extraSteps, int secondsLater, bool accepted)
    {
        var shown = T0.AddSeconds(1_800_000_000);
        Assert.Equal(accepted, Rfc.Accepts(Rfc.CodeAt(shown), shown.AddSeconds(secondsLater), extraSteps));
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12a456")]
    [InlineData("١٢٣٤٥٦")] // non-ASCII digits
    public void Malformed_codes_are_never_accepted(string code) =>
        Assert.False(Rfc.Accepts(code, T0.AddSeconds(1_800_000_000), extraSteps: 4));

    [Fact]
    public void Each_session_gets_its_own_random_secret() =>
        Assert.NotEqual(SessionCode.CreateFor(Guid.NewGuid()).Secret, SessionCode.CreateFor(Guid.NewGuid()).Secret);
}
