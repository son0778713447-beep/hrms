using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrms.Modules.Allocation.Migrations
{
    /// <inheritdoc />
    public partial class AddOverrideNote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "override_at",
                schema: "alloc",
                table: "assignments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "override_note",
                schema: "alloc",
                table: "assignments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "alloc",
                table: "assignments",
                keyColumn: "id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666601"),
                columns: new[] { "override_at", "override_note" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                schema: "alloc",
                table: "assignments",
                keyColumn: "id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666602"),
                columns: new[] { "override_at", "override_note" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                schema: "alloc",
                table: "assignments",
                keyColumn: "id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666603"),
                columns: new[] { "override_at", "override_note" },
                values: new object[] { null, null });

            migrationBuilder.AddCheckConstraint(
                name: "ck_assignments_override_note",
                schema: "alloc",
                table: "assignments",
                sql: "[override_note] IS NULL OR LEN(LTRIM(RTRIM([override_note]))) >= 10");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_assignments_override_note",
                schema: "alloc",
                table: "assignments");

            migrationBuilder.DropColumn(
                name: "override_at",
                schema: "alloc",
                table: "assignments");

            migrationBuilder.DropColumn(
                name: "override_note",
                schema: "alloc",
                table: "assignments");
        }
    }
}
