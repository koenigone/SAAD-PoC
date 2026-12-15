using AttendanceMonitoring.Attendance;

namespace AttendanceMonitoring.Worker;

/// <summary>Calls SessionLifecycleJob.Run(now) at start-up and then every minute (Figure 8).</summary>
internal sealed class SessionLifecycleTimer(SessionLifecycleJob job, TimeProvider clock, ILogger<SessionLifecycleTimer> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        do
        {
            try
            {
                await job.Run(clock.GetUtcNow().UtcDateTime, stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // Logged without personal data; the next run catches up from lastRun.
                logger.LogError(e, "Session lifecycle run failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
