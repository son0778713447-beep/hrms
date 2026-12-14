using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrms.Modules.Projects.Migrations
{
    /// <inheritdoc />
    public partial class SeedManagerDA002 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "proj",
                table: "projects",
                keyColumn: "id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555502"),
                column: "project_manager_id",
                value: new Guid("22222222-2222-2222-2222-222222222202"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "proj",
                table: "projects",
                keyColumn: "id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555502"),
                column: "project_manager_id",
                value: new Guid("22222222-2222-2222-2222-222222222201"));
        }
    }
}
