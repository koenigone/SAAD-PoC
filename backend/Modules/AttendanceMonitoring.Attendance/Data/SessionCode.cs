using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AttendanceMonitoring.Attendance.Data;

/// <summary>
/// attendance.session_codes: one per session, created by SessionLifecycleJob.
/// A new 6-digit code every 30 seconds from the session's secret, worked out like a TOTP (RFC 6238),
/// so nothing is stored per code. The secret is encrypted before it is saved (Table 6).
/// </summary>
internal sealed class SessionCode
{
    public const int Digits = 6;

    public Guid SessionId { get; set; }
    public byte[] Secret { get; set; } = [];
    public short StepSeconds { get; set; } = 30;

    public static SessionCode CreateFor(Guid sessionId) =>
        new() { SessionId = sessionId, Secret = RandomNumberGenerator.GetBytes(20) };

    /// <summary>The code shown at this moment.</summary>
    public string CodeAt(DateTime now) => CodeForStep(StepAt(now));

    /// <summary>Seconds until the code shown now changes.</summary>
    public int SecondsLeft(DateTime now) => StepSeconds - (int)(UnixSeconds(now) % StepSeconds);

    /// <summary>
    /// The current or previous code is accepted, so a code lasts about a minute (ADR06).
    /// Learning Contract students also get their extra 30-second steps (1 to 4).
    /// </summary>
    public bool Accepts(string code, DateTime now, int extraSteps)
    {
        if (code is not { Length: Digits } || !code.All(char.IsAsciiDigit))
        {
            return false;
        }

        var current = StepAt(now);
        var accepted = false;
        for (var back = 0; back <= 1 + extraSteps; back++)
        {
            // Compare every allowed code in fixed time so the answer time gives nothing away.
            accepted |= CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(CodeForStep(current - back)), Encoding.ASCII.GetBytes(code));
        }
        return accepted;
    }

    private long StepAt(DateTime now) => UnixSeconds(now) / StepSeconds;

    private static long UnixSeconds(DateTime now) => new DateTimeOffset(DateTime.SpecifyKind(now, DateTimeKind.Utc)).ToUnixTimeSeconds();

    // RFC 4226 section 5.3: HMAC-SHA-1 of the step counter, dynamic truncation, last 6 digits.
    private string CodeForStep(long step)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        var hash = HMACSHA1.HashData(Secret, counter);
        var offset = hash[^1] & 0x0F;
        var value = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset, 4)) & 0x7FFFFFFF;
        return (value % 1_000_000).ToString("D6");
    }
}
