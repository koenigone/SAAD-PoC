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

    /// <summary>
    /// One session taught by tutor Sam for three enrolled students (with the Student role),
    /// student 3 on a Learning Contract (2 extra steps).
    /// </summary>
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
            INSERT INTO academic.teaching_allocations (session_id, staff_id) VALUES ('{data.SessionId}', '00000000-0000-0000-0000-000000000201');
            INSERT INTO identity.users (id, university_id, display_name, email)
            SELECT id, 'T' || substr(id::text, 1, 8), 'Test student', id::text || '@test.example' FROM unnest(@students) AS id;
            INSERT INTO identity.role_assignments (id, user_id, role)
            SELECT gen_random_uuid(), id, 'Student' FROM unnest(@students) AS id;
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

    /// <summary>Enrols one more student (with the Student role) after the session was prepared.</summary>
    public async Task<Guid> EnrolLateStudentAsync()
    {
        var late = Guid.NewGuid();
        LateStudents.Add(late);
        await ExecuteAsync($"""
            INSERT INTO identity.users (id, university_id, display_name, email) VALUES ('{late}', 'L{late.ToString()[..8]}', 'Late student', '{late}@test.example');
            INSERT INTO identity.role_assignments (id, user_id, role) VALUES (gen_random_uuid(), '{late}', 'Student');
            INSERT INTO academic.enrolments (module_occurrence_id, student_id) VALUES ('{ModuleOccurrenceId}', '{late}');
            """);
        return late;
    }

    private List<Guid> LateStudents { get; } = [];

    public async Task<bool> HasCodeAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT count(*) FROM attendance.session_codes WHERE session_id = @s", connection);
        command.Parameters.AddWithValue("s", SessionId);
        return (long)(await command.ExecuteScalarAsync())! == 1;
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
        DELETE FROM identity.role_assignments WHERE user_id = ANY(@students);
        DELETE FROM identity.users WHERE id = ANY(@students);
        """, students: [.. Students, .. LateStudents]);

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
