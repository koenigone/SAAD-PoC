using AttendanceMonitoring.IdentityAccess.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AttendanceMonitoring.IdentityAccess
{
    public static class IdentityAccessModule
    {
        // register the identity and access module's services
        public static IServiceCollection AddIdentityAccessModule(this IServiceCollection services, string connectionString)
            => services
                .AddScoped<IAccessPolicy, AccessPolicy>()
                .AddScoped<IUserProfileQuery, UserProfileQuery>()
                .AddDbContext<IdentityAccessDbContext>(options => options.UseNpgsql(connectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", IdentityAccessDbContext.Schema)));

        // apply the identity migrations to the identity schema
        public static async Task MigrateIdentityAccessModuleAsync(this IServiceProvider services)
        {
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IdentityAccessDbContext>().Database.MigrateAsync();
        }
    }
}
