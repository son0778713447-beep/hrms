using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrms.Modules.Allocation.Migrations
{
    /// <inheritdoc />
    public partial class AddAssignmentAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Refuse incompatible existing rows. Never normalize/delete historical data silently.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [alloc].[assignments]
                    WHERE [allocation_pct] < 5 OR [allocation_pct] > 100 OR [allocation_pct] % 5 <> 0)
                    THROW 51001, 'Allocation preflight failed: existing percentages violate multiples of five. Review records before migration.', 1;
                """);
            migrationBuilder.DropCheckConstraint(
                name: "ck_assignments_pct",
                schema: "alloc",
                table: "assignments");

            migrationBuilder.CreateTable(
                name: "assignment_audits",
                schema: "alloc",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    assignment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    action = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    actor_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    before_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    after_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assignment_audits", x => x.id);
                    table.ForeignKey(
                        name: "FK_assignment_audits_assignments_assignment_id",
                        column: x => x.assignment_id,
                        principalSchema: "alloc",
                        principalTable: "assignments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_assignments_pct",
                schema: "alloc",
                table: "assignments",
                sql: "[allocation_pct] >= 5 AND [allocation_pct] <= 100 AND [allocation_pct] % 5 = 0");

            migrationBuilder.CreateIndex(
                name: "IX_assignment_audits_assignment_id_occurred_at",
                schema: "alloc",
                table: "assignment_audits",
                columns: new[] { "assignment_id", "occurred_at" });

            // A current snapshot cannot reconstruct edits that happened before this feature existed.
            migrationBuilder.Sql("""
                INSERT INTO [alloc].[assignment_audits]
                    ([id], [assignment_id], [action], [actor_id], [occurred_at], [before_json], [after_json], [reason])
                SELECT NEWID(), a.[id], N'ImportedLegacy', '00000000-0000-0000-0000-000000000000',
                    SYSUTCDATETIME(), NULL,
                    (SELECT a.[id] AS Id, a.[project_id] AS ProjectId, a.[employee_id] AS EmployeeId,
                        a.[allocation_pct] AS AllocationPct, a.[from_date] AS FromDate, a.[to_date] AS ToDate,
                        a.[is_active] AS IsActive, a.[created_at] AS CreatedAt, a.[cancelled_at] AS CancelledAt,
                        a.[override_note] AS OverrideNote, a.[override_at] AS OverrideAt, a.[override_by] AS OverrideBy
                        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES),
                    N'Imported current snapshot; original change history and actor are not reconstructed.'
                FROM [alloc].[assignments] a;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assignment_audits",
                schema: "alloc");

            migrationBuilder.DropCheckConstraint(
                name: "ck_assignments_pct",
                schema: "alloc",
                table: "assignments");

            migrationBuilder.AddCheckConstraint(
                name: "ck_assignments_pct",
                schema: "alloc",
                table: "assignments",
                sql: "[allocation_pct] >= 5 AND [allocation_pct] <= 100");
        }
    }
}
