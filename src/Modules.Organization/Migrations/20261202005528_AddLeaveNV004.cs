using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrms.Modules.Organization.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaveNV004 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "org",
                table: "leave_requests",
                columns: new[] { "id", "employee_id", "from_date", "status", "to_date" },
                values: new object[] { new Guid("44444444-4444-4444-4444-444444444403"), new Guid("22222222-2222-2222-2222-222222222204"), new DateOnly(2026, 12, 20), "DaDuyet", new DateOnly(2026, 12, 22) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "org",
                table: "leave_requests",
                keyColumn: "id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444403"));
        }
    }
}
