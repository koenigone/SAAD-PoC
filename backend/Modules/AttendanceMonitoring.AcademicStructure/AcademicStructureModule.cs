using AttendanceMonitoring.AcademicStructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AttendanceMonitoring.AcademicStructure
{
    public static class AcademicStructureModule
    {
        // register the academic structure module's services
        public static IServiceCollection AddAcademicStructureModule(this IServiceCollection services, string connectionString)
            => services
                .AddScoped<IAcademicStructureQuery, AcademicStructureService>()
                .AddDbContext<AcademicStructureDbContext>(options => options.UseNpgsql(connectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AcademicStructureDbContext.Schema)));

        // apply the academic structure migrations to the academic schema
        public static async Task MigrateAcademicStructureModuleAsync(this IServiceProvider services)
        {
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AcademicStructureDbContext>().Database.MigrateAsync();
        }
    }
}
