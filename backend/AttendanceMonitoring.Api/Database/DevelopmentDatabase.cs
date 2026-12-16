using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.IdentityAccess;
using Npgsql;

namespace AttendanceMonitoring.Api.Database
{
    /// <summary>
    /// development only: applies each module's migrations to its own schema, then loads the seed data
    ///
    /// in production, migrations are applied as a release step and data comes from the university imports
    /// </summary>
    internal static class DevelopmentDatabase
    {
        public static async Task MigrateAndSeedAsync(WebApplication app, string connectionString)
        {
            await app.Services.MigrateIdentityAccessModuleAsync();
            await app.Services.MigrateAcademicStructureModuleAsync();
            await app.Services.MigrateAttendanceModuleAsync();

            // load the seed data
            string seedSql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Database", "seed-development.sql"));
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(seedSql, connection);
            await command.ExecuteNonQueryAsync();

            // the seed may just have moved the class in progress to now. Prepare it here, so its code and entries
            // exist whether the worker's first run came before or after this (it only looks ahead from its last run).
            DateTime now = app.Services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
            await app.Services.GetRequiredService<SessionLifecycleJob>().PrepareSessionsInProgress(now);
        }
    }
}
