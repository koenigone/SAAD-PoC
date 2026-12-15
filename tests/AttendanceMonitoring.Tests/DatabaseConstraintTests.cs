using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AttendanceMonitoring.Tests;

/// <summary>
/// Checks the constraints in Figure 9 against the real PostgreSQL database.
/// Each test runs in a transaction that is rolled back, so the seed data is not changed.
/// Needs the AttendanceDb connection string in the API's user-secrets and the API started once (it applies the migrations).
/// </summary>
[Collection(DatabaseCollection.Name)]
public class DatabaseConstraintTests
{
    private static readonly string ConnectionString =
        new ConfigurationBuilder().AddUserSecrets<Program>().AddEnvironmentVariables().Build()
            .GetConnectionString("AttendanceDb")
        ?? throw new InvalidOperationException("Set ConnectionStrings:AttendanceDb with dotnet user-secrets (see README).");

    [Fact]
    public async Task Each_module_has_its_own_schema_with_the_tables_in_figure_9()
    {
        var tables = await QueryAsync(@"
            SELECT table_schema || '.' || table_name FROM information_schema.tables
            WHERE table_schema IN ('identity', 'academic', 'attendance') AND table_name <> '__EFMigrationsHistory'
            ORDER BY 1");

        Assert.Equal(
            [
                "academic.enrolments", "academic.module_occurrences", "academic.sessions", "academic.teaching_allocations",
                "attendance.attendance_records", "attendance.learning_contract_extensions", "attendance.session_codes",
                "identity.role_assignments", "identity.users",
            ],
            tables);
    }

    [Fact]
    public async Task A_second_entry_for_the_same_student_and_session_is_rejected()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => InRolledBackTransactionAsync(@"
            INSERT INTO attendance.attendance_records (id, student_id, session_id)
            VALUES (gen_random_uuid(), '10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001'),
                   (gen_random_uuid(), '10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001')"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }

    [Fact]
    public async Task A_status_outside_the_six_statuses_is_rejected()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => InRolledBackTransactionAsync(@"
            INSERT INTO attendance.attendance_records (id, student_id, session_id, status)
            VALUES (gen_random_uuid(), gen_random_uuid(), gen_random_uuid(), 'Maybe')"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    [Fact]
    public async Task A_new_entry_starts_as_NotRecorded()
    {
        var status = await InRolledBackTransactionAsync(@"
            INSERT INTO attendance.attendance_records (id, student_id, session_id)
            VALUES (gen_random_uuid(), gen_random_uuid(), gen_random_uuid())
            RETURNING status");

        Assert.Equal("NotRecorded", status);
    }

    [Fact]
    public async Task Extra_steps_outside_1_to_4_are_rejected()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => InRolledBackTransactionAsync(@"
            INSERT INTO attendance.learning_contract_extensions (student_id, extra_steps)
            VALUES (gen_random_uuid(), 5)"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    private static async Task<object?> InRolledBackTransactionAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        var result = await command.ExecuteScalarAsync();
        await transaction.RollbackAsync();
        return result;
    }

    private static async Task<List<string>> QueryAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add(reader.GetString(0));
        }
        return rows;
    }
}
