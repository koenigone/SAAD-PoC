using Microsoft.Extensions.DependencyInjection;

namespace AttendanceMonitoring.AnalyticsReporting;

public static class AnalyticsReportingModule
{
    // No DbContext: Analytics & Reporting reads through the other modules' interfaces (ADR02).
    public static IServiceCollection AddAnalyticsReportingModule(this IServiceCollection services) =>
        services.AddScoped<IAttendanceAnalytics, AnalyticsService>();
}
