using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrms.Modules.Allocation.Migrations
{
    /// <inheritdoc />
    public partial class AddOverrideBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "override_by",
                schema: "alloc",
                table: "assignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "alloc",
                table: "assignments",
                keyColumn: "id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666601"),
                column: "override_by",
                value: null);

            migrationBuilder.UpdateData(
                schema: "alloc",
                table: "assignments",
                keyColumn: "id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666602"),
                column: "override_by",
                value: null);

            migrationBuilder.UpdateData(
                schema: "alloc",
                table: "assignments",
                keyColumn: "id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666603"),
                column: "override_by",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "override_by",
                schema: "alloc",
                table: "assignments");
        }
    }
}
