using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AttendanceMonitoring.Attendance.Data
{
    /// <summary>
    /// attendance.session_codes: one per session, created by SessionLifecycleJob
    ///
    /// breakdown:
    /// -a new 6 digit code every 30 seconds from the session's secret, worked out like a TOTP (RFC 6238)
    /// -nothing is stored per code, only the secret
    /// -the secret is encrypted before it is saved (table 6)
    /// </summary>
    internal sealed class SessionCode
    {
        public const int Digits = 6;

        public Guid SessionId { get; set; }
        public byte[] Secret { get; set; } = Array.Empty<byte>();
        public short StepSeconds { get; set; } = 30;

        // new code row with a random 20 byte secret
        public static SessionCode CreateFor(Guid sessionId)
            => new() { SessionId = sessionId, Secret = RandomNumberGenerator.GetBytes(20) };

        // the code shown at this moment
        public string CodeAt(DateTime now) => CodeForStep(StepAt(now));

        // seconds until the code shown now changes
        public int SecondsLeft(DateTime now) => StepSeconds - (int)(UnixSeconds(now) % StepSeconds);

        /* the current or previous code is accepted, so a code lasts about a minute (ADR06)
         * learning contract students also get their extra 30 second steps (1 to 4)
         */
        public bool Accepts(string code, DateTime now, int extraSteps)
        {
            if (code == null || code.Length != Digits || !code.All(char.IsAsciiDigit)) return false; // must be 6 digits

            long current = StepAt(now);
            bool accepted = false;

            for (int back = 0; back <= 1 + extraSteps; back++)
            {
                // compare every allowed code in fixed time so the answer time gives nothing away.
                accepted |= CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(CodeForStep(current - back)), Encoding.ASCII.GetBytes(code));
            }

            return accepted;
        }

        private long StepAt(DateTime now) => UnixSeconds(now) / StepSeconds;

        private static long UnixSeconds(DateTime now)
            => new DateTimeOffset(DateTime.SpecifyKind(now, DateTimeKind.Utc)).ToUnixTimeSeconds();

        /* RFC 4226 section 5.3:
         * -HMAC-SHA-1 of the step counter
         * -dynamic truncation
         * -last 6 digits
         */
        private string CodeForStep(long step)
        {
            Span<byte> counter = stackalloc byte[8];
            BinaryPrimitives.WriteInt64BigEndian(counter, step);

            byte[] hash = HMACSHA1.HashData(Secret, counter);
            int offset = hash[^1] & 0x0F;
            int value = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset, 4)) & 0x7FFFFFFF;

            return (value % 1_000_000).ToString("D6");
        }
    }
}
