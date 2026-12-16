using AttendanceMonitoring.Attendance.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AttendanceMonitoring.Attendance
{
    public static class AttendanceModule
    {
        /* register the attendance module's services
         * keysFolder is where the data protection key ring that encrypts code secrets is kept, outside the repository
         * the api and the worker must use the same folder
         */
        public static IServiceCollection AddAttendanceModule(this IServiceCollection services, string connectionString, string keysFolder)
        {
            var dataProtection = services.AddDataProtection()
                .SetApplicationName("AttendanceMonitoring")
                .PersistKeysToFileSystem(new DirectoryInfo(keysFolder));

            if (OperatingSystem.IsWindows())
                dataProtection.ProtectKeysWithDpapi(); // keys readable only by this windows user

            // one AttendanceService behind both interfaces
            return services
                .AddScoped<AttendanceService>()
                .AddScoped<IAttendanceService>(sp => sp.GetRequiredService<AttendanceService>())
                .AddScoped<IAttendanceQuery>(sp => sp.GetRequiredService<AttendanceService>())
                .AddSingleton<SessionLifecycleJob>()
                .AddDbContext<AttendanceDbContext>(options => options.UseNpgsql(connectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AttendanceDbContext.Schema)));
        }

        // apply the attendance migrations to the attendance schema
        public static async Task MigrateAttendanceModuleAsync(this IServiceProvider services)
        {
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AttendanceDbContext>().Database.MigrateAsync();
        }
    }
}
