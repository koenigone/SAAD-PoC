using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AttendanceMonitoring.Tests;

/// <summary>Creates a separate module occurrence, session and students in the shared database, and removes them again.</summary>
internal sealed class TestData : IAsyncDisposable
{
    public static readonly string ConnectionString =
        new ConfigurationBuilder().AddUserSecrets<Program>().AddEnvironmentVariables().Build().GetConnectionString("AttendanceDb")
        ?? throw new InvalidOperationException("Set ConnectionStrings:AttendanceDb with dotnet user-secrets (see README).");

    public Guid ModuleOccurrenceId { get; } = Guid.NewGuid();
    public Guid SessionId { get; } = Guid.NewGuid();
    public Guid[] Students { get; } = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];

    /// <summary>One session for three enrolled students, with student 3 on a Learning Contract (2 extra steps).</summary>
    public static async Task<TestData> CreateAsync(DateTime startsAt, DateTime endsAt)
    {
        var data = new TestData();
        await data.ExecuteAsync($"""
            INSERT INTO academic.module_occurrences (id, module_code, title, academic_year, semester)
            VALUES ('{data.ModuleOccurrenceId}', 'T{data.ModuleOccurrenceId.ToString()[..8]}', 'Test module', '2026/27', 1);
            INSERT INTO academic.sessions (id, module_occurrence_id, type, teaching_week, starts_at, ends_at, room)
            VALUES ('{data.SessionId}', '{data.ModuleOccurrenceId}', 'Lecture', 1, @starts, @ends, 'Test');
            INSERT INTO academic.enrolments (module_occurrence_id, student_id)
            SELECT '{data.ModuleOccurrenceId}', unnest(@students);
            INSERT INTO attendance.learning_contract_extensions (student_id, extra_steps) VALUES ('{data.Students[2]}', 2);
            """, startsAt, endsAt, data.Students);
        return data;
    }

    public async Task<List<(Guid StudentId, string Status)>> EntriesAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT student_id, status FROM attendance.attendance_records WHERE session_id = @s ORDER BY student_id", connection);
        command.Parameters.AddWithValue("s", SessionId);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<(Guid, string)>();
        while (await reader.ReadAsync())
        {
            rows.Add((reader.GetGuid(0), reader.GetString(1)));
        }
        return rows;
    }

    public Task SetStatusAsync(Guid studentId, string status) =>
        ExecuteAsync($"UPDATE attendance.attendance_records SET status = '{status}' WHERE session_id = '{SessionId}' AND student_id = '{studentId}'");

    public async ValueTask DisposeAsync() => await ExecuteAsync($"""
        DELETE FROM attendance.attendance_records WHERE session_id = '{SessionId}';
        DELETE FROM attendance.session_codes WHERE session_id = '{SessionId}';
        DELETE FROM attendance.learning_contract_extensions WHERE student_id = ANY(@students);
        DELETE FROM academic.teaching_allocations WHERE session_id = '{SessionId}';
        DELETE FROM academic.enrolments WHERE module_occurrence_id = '{ModuleOccurrenceId}';
        DELETE FROM academic.sessions WHERE id = '{SessionId}';
        DELETE FROM academic.module_occurrences WHERE id = '{ModuleOccurrenceId}';
        """, students: Students);

    private async Task ExecuteAsync(string sql, DateTime? starts = null, DateTime? ends = null, Guid[]? students = null)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        if (starts is not null) command.Parameters.AddWithValue("starts", starts.Value);
        if (ends is not null) command.Parameters.AddWithValue("ends", ends.Value);
        if (students is not null) command.Parameters.AddWithValue("students", students);
        await command.ExecuteNonQueryAsync();
    }
}
