using AttendanceMonitoring.AcademicStructure;
using AttendanceMonitoring.Attendance;
using AttendanceMonitoring.IdentityAccess;
using Npgsql;

namespace AttendanceMonitoring.Api.Database;

/// <summary>
/// Development only: applies each module's migrations to its own schema, then loads the seed data.
/// In production, migrations are applied as a release step and data comes from the university imports.
/// </summary>
internal static class DevelopmentDatabase
{
    public static async Task MigrateAndSeedAsync(WebApplication app, string connectionString)
    {
        await app.Services.MigrateIdentityAccessModuleAsync();
        await app.Services.MigrateAcademicStructureModuleAsync();
        await app.Services.MigrateAttendanceModuleAsync();

        var seedSql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Database", "seed-development.sql"));
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(seedSql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
