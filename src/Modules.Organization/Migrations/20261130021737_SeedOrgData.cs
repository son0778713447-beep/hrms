using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Hrms.Modules.Organization.Migrations
{
    /// <inheritdoc />
    public partial class SeedOrgData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "org",
                table: "departments",
                columns: new[] { "id", "code", "is_active", "name" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111101"), "CNTT", true, "Phòng Công nghệ thông tin" },
                    { new Guid("11111111-1111-1111-1111-111111111102"), "KT", true, "Phòng Kế toán" }
                });

            migrationBuilder.InsertData(
                schema: "org",
                table: "skills",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { new Guid("33333333-3333-3333-3333-333333333301"), "C#" },
                    { new Guid("33333333-3333-3333-3333-333333333302"), "ASP.NET Core" },
                    { new Guid("33333333-3333-3333-3333-333333333303"), "SQL Server" },
                    { new Guid("33333333-3333-3333-3333-333333333304"), "React" },
                    { new Guid("33333333-3333-3333-3333-333333333305"), "TypeScript" },
                    { new Guid("33333333-3333-3333-3333-333333333306"), "Phân tích nghiệp vụ" },
                    { new Guid("33333333-3333-3333-3333-333333333307"), "Kiểm thử" },
                    { new Guid("33333333-3333-3333-3333-333333333308"), "DevOps" }
                });

            migrationBuilder.InsertData(
                schema: "org",
                table: "employees",
                columns: new[] { "id", "code", "department_id", "full_name", "is_active", "joined_date", "position_name" },
                values: new object[,]
                {
                    { new Guid("22222222-2222-2222-2222-222222222201"), "NV001", new Guid("11111111-1111-1111-1111-111111111101"), "Nguyễn Trường Sơn", true, new DateOnly(2023, 3, 1), "Nhóm trưởng kỹ thuật" },
                    { new Guid("22222222-2222-2222-2222-222222222202"), "NV002", new Guid("11111111-1111-1111-1111-111111111101"), "Trần Nhật An", true, new DateOnly(2024, 6, 15), "Lập trình viên backend" },
                    { new Guid("22222222-2222-2222-2222-222222222203"), "NV003", new Guid("11111111-1111-1111-1111-111111111101"), "Lê Hoàng Quân", true, new DateOnly(2024, 9, 2), "Lập trình viên full-stack" },
                    { new Guid("22222222-2222-2222-2222-222222222204"), "NV004", new Guid("11111111-1111-1111-1111-111111111101"), "Phạm Minh Châu", true, new DateOnly(2022, 1, 10), "Chuyên viên phân tích nghiệp vụ" },
                    { new Guid("22222222-2222-2222-2222-222222222205"), "NV005", new Guid("11111111-1111-1111-1111-111111111102"), "Võ Thị Hồng", true, new DateOnly(2021, 8, 20), "Kế toán tổng hợp" },
                    { new Guid("22222222-2222-2222-2222-222222222206"), "NV006", new Guid("11111111-1111-1111-1111-111111111102"), "Đặng Quốc Bảo", false, new DateOnly(2020, 5, 5), "Kế toán viên" }
                });

            migrationBuilder.InsertData(
                schema: "org",
                table: "employee_skills",
                columns: new[] { "employee_id", "skill_id", "is_approved", "level", "years" },
                values: new object[,]
                {
                    { new Guid("22222222-2222-2222-2222-222222222201"), new Guid("33333333-3333-3333-3333-333333333301"), true, 5, 4.0m },
                    { new Guid("22222222-2222-2222-2222-222222222201"), new Guid("33333333-3333-3333-3333-333333333302"), true, 5, 4.0m },
                    { new Guid("22222222-2222-2222-2222-222222222201"), new Guid("33333333-3333-3333-3333-333333333303"), true, 4, 3.0m },
                    { new Guid("22222222-2222-2222-2222-222222222202"), new Guid("33333333-3333-3333-3333-333333333301"), true, 4, 2.0m },
                    { new Guid("22222222-2222-2222-2222-222222222202"), new Guid("33333333-3333-3333-3333-333333333303"), true, 3, 2.0m },
                    { new Guid("22222222-2222-2222-2222-222222222202"), new Guid("33333333-3333-3333-3333-333333333307"), true, 3, 1.5m },
                    { new Guid("22222222-2222-2222-2222-222222222203"), new Guid("33333333-3333-3333-3333-333333333302"), true, 3, 2.0m },
                    { new Guid("22222222-2222-2222-2222-222222222203"), new Guid("33333333-3333-3333-3333-333333333304"), true, 4, 2.5m },
                    { new Guid("22222222-2222-2222-2222-222222222203"), new Guid("33333333-3333-3333-3333-333333333305"), true, 4, 2.5m },
                    { new Guid("22222222-2222-2222-2222-222222222204"), new Guid("33333333-3333-3333-3333-333333333306"), true, 5, 5.0m },
                    { new Guid("22222222-2222-2222-2222-222222222204"), new Guid("33333333-3333-3333-3333-333333333307"), true, 4, 3.0m },
                    { new Guid("22222222-2222-2222-2222-222222222205"), new Guid("33333333-3333-3333-3333-333333333306"), false, 3, 4.0m }
                });

            migrationBuilder.InsertData(
                schema: "org",
                table: "leave_requests",
                columns: new[] { "id", "employee_id", "from_date", "status", "to_date" },
                values: new object[,]
                {
                    { new Guid("44444444-4444-4444-4444-444444444401"), new Guid("22222222-2222-2222-2222-222222222202"), new DateOnly(2026, 12, 10), "DaDuyet", new DateOnly(2026, 12, 12) },
                    { new Guid("44444444-4444-4444-4444-444444444402"), new Guid("22222222-2222-2222-2222-222222222203"), new DateOnly(2026, 12, 20), "ChoDuyet", new DateOnly(2026, 12, 25) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222201"), new Guid("33333333-3333-3333-3333-333333333301") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222201"), new Guid("33333333-3333-3333-3333-333333333302") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222201"), new Guid("33333333-3333-3333-3333-333333333303") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222202"), new Guid("33333333-3333-3333-3333-333333333301") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222202"), new Guid("33333333-3333-3333-3333-333333333303") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222202"), new Guid("33333333-3333-3333-3333-333333333307") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222203"), new Guid("33333333-3333-3333-3333-333333333302") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222203"), new Guid("33333333-3333-3333-3333-333333333304") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222203"), new Guid("33333333-3333-3333-3333-333333333305") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222204"), new Guid("33333333-3333-3333-3333-333333333306") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222204"), new Guid("33333333-3333-3333-3333-333333333307") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employee_skills",
                keyColumns: new[] { "employee_id", "skill_id" },
                keyValues: new object[] { new Guid("22222222-2222-2222-2222-222222222205"), new Guid("33333333-3333-3333-3333-333333333306") });

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222206"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "leave_requests",
                keyColumn: "id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444401"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "leave_requests",
                keyColumn: "id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444402"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "skills",
                keyColumn: "id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333308"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222201"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222202"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222203"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222204"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "employees",
                keyColumn: "id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222205"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "skills",
                keyColumn: "id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333301"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "skills",
                keyColumn: "id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333302"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "skills",
                keyColumn: "id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333303"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "skills",
                keyColumn: "id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333304"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "skills",
                keyColumn: "id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333305"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "skills",
                keyColumn: "id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333306"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "skills",
                keyColumn: "id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333307"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "departments",
                keyColumn: "id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111101"));

            migrationBuilder.DeleteData(
                schema: "org",
                table: "departments",
                keyColumn: "id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111102"));
        }
    }
}
