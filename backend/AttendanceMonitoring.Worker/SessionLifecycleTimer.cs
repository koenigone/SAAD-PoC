using AttendanceMonitoring.Attendance;

namespace AttendanceMonitoring.Worker
{
    // calls SessionLifecycleJob.Run(now) at start up and then every minute (figure 8)
    internal sealed class SessionLifecycleTimer : BackgroundService
    {
        private readonly SessionLifecycleJob _job;
        private readonly TimeProvider _clock;
        private readonly ILogger<SessionLifecycleTimer> _logger;

        public SessionLifecycleTimer(SessionLifecycleJob job, TimeProvider clock, ILogger<SessionLifecycleTimer> logger)
        {
            _job = job;
            _clock = clock;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), _clock);

            do
            {
                try
                {
                    await _job.Run(_clock.GetUtcNow().UtcDateTime, stoppingToken);
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    // logged without personal data, the next run catches up from lastRun
                    _logger.LogError(e, "Session lifecycle run failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
