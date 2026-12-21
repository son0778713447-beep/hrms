using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrms.Modules.Organization.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeContact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "email",
                schema: "org",
                table: "employees",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "phone",
                schema: "org",
                table: "employees",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222201"),
                columns: new[] { "email", "phone" },
                values: new object[] { "nv001@hrms.local", "0900000001" });

            migrationBuilder.UpdateData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222202"),
                columns: new[] { "email", "phone" },
                values: new object[] { "nv002@hrms.local", "0900000002" });

            migrationBuilder.UpdateData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222203"),
                columns: new[] { "email", "phone" },
                values: new object[] { "nv003@hrms.local", "0900000003" });

            migrationBuilder.UpdateData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222204"),
                columns: new[] { "email", "phone" },
                values: new object[] { "nv004@hrms.local", "0900000004" });

            migrationBuilder.UpdateData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222205"),
                columns: new[] { "email", "phone" },
                values: new object[] { "nv005@hrms.local", "0900000005" });

            migrationBuilder.UpdateData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222206"),
                columns: new[] { "email", "phone" },
                values: new object[] { "nv006@hrms.local", "0900000006" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "email",
                schema: "org",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "phone",
                schema: "org",
                table: "employees");
        }
    }
}
