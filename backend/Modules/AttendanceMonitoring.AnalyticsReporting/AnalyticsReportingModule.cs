using Microsoft.Extensions.DependencyInjection;

namespace AttendanceMonitoring.AnalyticsReporting
{
    public static class AnalyticsReportingModule
    {
        // no DbContext: analytics and reporting reads through the other modules' interfaces (ADR02)
        public static IServiceCollection AddAnalyticsReportingModule(this IServiceCollection services)
            => services.AddScoped<IAttendanceAnalytics, AnalyticsService>();
    }
}
