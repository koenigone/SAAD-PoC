using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AttendanceMonitoring.Attendance.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "attendance");

            migrationBuilder.CreateTable(
                name: "attendance_records",
                schema: "attendance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "NotRecorded"),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_records", x => x.id);
                    table.CheckConstraint("ck_attendance_records_status", "status IN ('NotRecorded', 'Present', 'LateArrival', 'LeftEarly', 'AuthorisedAbsence', 'Absent')");
                });

            migrationBuilder.CreateTable(
                name: "learning_contract_extensions",
                schema: "attendance",
                columns: table => new
                {
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    extra_steps = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_learning_contract_extensions", x => x.student_id);
                    table.CheckConstraint("ck_learning_contract_extensions_extra_steps", "extra_steps BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "session_codes",
                schema: "attendance",
                columns: table => new
                {
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    secret = table.Column<byte[]>(type: "bytea", nullable: false),
                    step_seconds = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)30)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_codes", x => x.session_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_records_session_id",
                schema: "attendance",
                table: "attendance_records",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "IX_attendance_records_student_id_session_id",
                schema: "attendance",
                table: "attendance_records",
                columns: new[] { "student_id", "session_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "attendance_records",
                schema: "attendance");

            migrationBuilder.DropTable(
                name: "learning_contract_extensions",
                schema: "attendance");

            migrationBuilder.DropTable(
                name: "session_codes",
                schema: "attendance");
        }
    }
}
