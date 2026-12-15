namespace AttendanceMonitoring.Tests;

/// <summary>
/// Tests that start the API or use the shared PostgreSQL database run one class at a time,
/// because each API start runs the development seed.
/// </summary>
[CollectionDefinition(Name)]
public sealed class DatabaseCollection
{
    public const string Name = "Database";
}
