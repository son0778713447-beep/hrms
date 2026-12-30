using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Hrms.Modules.Allocation.Migrations
{
    /// <inheritdoc />
    public partial class InitialAlloc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "alloc");

            migrationBuilder.CreateTable(
                name: "assignments",
                schema: "alloc",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    project_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    allocation_pct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    from_date = table.Column<DateOnly>(type: "date", nullable: false),
                    to_date = table.Column<DateOnly>(type: "date", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    cancelled_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assignments", x => x.id);
                    table.CheckConstraint("ck_assignments_pct", "[allocation_pct] >= 5 AND [allocation_pct] <= 100");
                    table.CheckConstraint("ck_assignments_range", "[from_date] < [to_date]");
                });

            migrationBuilder.InsertData(
                schema: "alloc",
                table: "assignments",
                columns: new[] { "id", "allocation_pct", "cancelled_at", "created_at", "employee_id", "from_date", "is_active", "project_id", "to_date" },
                values: new object[,]
                {
                    { new Guid("66666666-6666-6666-6666-666666666601"), 50m, null, new DateTimeOffset(new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("22222222-2222-2222-2222-222222222201"), new DateOnly(2026, 12, 1), true, new Guid("55555555-5555-5555-5555-555555555501"), new DateOnly(2027, 3, 31) },
                    { new Guid("66666666-6666-6666-6666-666666666602"), 60m, null, new DateTimeOffset(new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("22222222-2222-2222-2222-222222222202"), new DateOnly(2026, 12, 1), true, new Guid("55555555-5555-5555-5555-555555555501"), new DateOnly(2027, 2, 28) },
                    { new Guid("66666666-6666-6666-6666-666666666603"), 40m, null, new DateTimeOffset(new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("22222222-2222-2222-2222-222222222203"), new DateOnly(2026, 12, 15), true, new Guid("55555555-5555-5555-5555-555555555502"), new DateOnly(2027, 1, 31) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_assignments_employee_id_from_date_to_date",
                schema: "alloc",
                table: "assignments",
                columns: new[] { "employee_id", "from_date", "to_date" });

            migrationBuilder.CreateIndex(
                name: "IX_assignments_project_id_is_active",
                schema: "alloc",
                table: "assignments",
                columns: new[] { "project_id", "is_active" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assignments",
                schema: "alloc");
        }
    }
}
