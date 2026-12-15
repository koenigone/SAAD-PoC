using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AttendanceMonitoring.AcademicStructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "academic");

            migrationBuilder.CreateTable(
                name: "module_occurrences",
                schema: "academic",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    module_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    academic_year = table.Column<string>(type: "char(7)", nullable: false),
                    semester = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_module_occurrences", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "enrolments",
                schema: "academic",
                columns: table => new
                {
                    module_occurrence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    teaching_group = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_enrolments", x => new { x.module_occurrence_id, x.student_id });
                    table.ForeignKey(
                        name: "FK_enrolments_module_occurrences_module_occurrence_id",
                        column: x => x.module_occurrence_id,
                        principalSchema: "academic",
                        principalTable: "module_occurrences",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sessions",
                schema: "academic",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    module_occurrence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    group_name = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    teaching_week = table.Column<short>(type: "smallint", nullable: false),
                    starts_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    room = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sessions", x => x.id);
                    table.CheckConstraint("ck_sessions_ends_after_starts", "ends_at > starts_at");
                    table.ForeignKey(
                        name: "FK_sessions_module_occurrences_module_occurrence_id",
                        column: x => x.module_occurrence_id,
                        principalSchema: "academic",
                        principalTable: "module_occurrences",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "teaching_allocations",
                schema: "academic",
                columns: table => new
                {
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teaching_allocations", x => new { x.session_id, x.staff_id });
                    table.ForeignKey(
                        name: "FK_teaching_allocations_sessions_session_id",
                        column: x => x.session_id,
                        principalSchema: "academic",
                        principalTable: "sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_module_occurrences_module_code_academic_year_semester",
                schema: "academic",
                table: "module_occurrences",
                columns: new[] { "module_code", "academic_year", "semester" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sessions_ends_at",
                schema: "academic",
                table: "sessions",
                column: "ends_at");

            migrationBuilder.CreateIndex(
                name: "IX_sessions_module_occurrence_id_starts_at",
                schema: "academic",
                table: "sessions",
                columns: new[] { "module_occurrence_id", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "IX_sessions_starts_at",
                schema: "academic",
                table: "sessions",
                column: "starts_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "enrolments",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "teaching_allocations",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "sessions",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "module_occurrences",
                schema: "academic");
        }
    }
}
