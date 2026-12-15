using AttendanceMonitoring.Attendance.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AttendanceMonitoring.Attendance;

public static class AttendanceModule
{
    public static IServiceCollection AddAttendanceModule(this IServiceCollection services, string connectionString) =>
        services
            .AddScoped<IAttendanceQuery, AttendanceQuery>()
            .AddDbContext<AttendanceDbContext>(options => options.UseNpgsql(connectionString,
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AttendanceDbContext.Schema)));

    public static async Task MigrateAttendanceModuleAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AttendanceDbContext>().Database.MigrateAsync();
    }
}
