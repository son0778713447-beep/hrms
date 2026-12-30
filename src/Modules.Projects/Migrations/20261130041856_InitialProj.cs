using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Hrms.Modules.Projects.Migrations
{
    /// <inheritdoc />
    public partial class InitialProj : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "proj");

            migrationBuilder.CreateTable(
                name: "projects",
                schema: "proj",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    project_manager_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    required_position_name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_projects", x => x.id);
                    table.CheckConstraint("ck_projects_range", "[start_date] < [end_date]");
                    table.CheckConstraint("ck_projects_status", "[status] IN ('Nhap','DangChay','TamDung','DaDong','DaHuy')");
                });

            migrationBuilder.CreateTable(
                name: "project_requirements",
                schema: "proj",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    project_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    skill_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    skill_name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    min_level = table.Column<int>(type: "int", nullable: false),
                    weight = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    headcount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_requirements", x => x.id);
                    table.CheckConstraint("ck_req_headcount", "[headcount] >= 1");
                    table.CheckConstraint("ck_req_min_level", "[min_level] BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_req_weight", "[weight] >= 1 AND [weight] <= 5");
                    table.ForeignKey(
                        name: "FK_project_requirements_projects_project_id",
                        column: x => x.project_id,
                        principalSchema: "proj",
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "proj",
                table: "projects",
                columns: new[] { "id", "code", "end_date", "is_active", "name", "project_manager_id", "required_position_name", "start_date", "status" },
                values: new object[,]
                {
                    { new Guid("55555555-5555-5555-5555-555555555501"), "DA001", new DateOnly(2027, 3, 31), true, "Hệ thống quản lý nhân sự", new Guid("22222222-2222-2222-2222-222222222201"), null, new DateOnly(2026, 12, 1), "DangChay" },
                    { new Guid("55555555-5555-5555-5555-555555555502"), "DA002", new DateOnly(2027, 2, 28), true, "Cổng thông tin nội bộ", new Guid("22222222-2222-2222-2222-222222222201"), "Lập trình viên backend", new DateOnly(2026, 12, 15), "DangChay" },
                    { new Guid("55555555-5555-5555-5555-555555555503"), "DA003", new DateOnly(2027, 2, 28), true, "Dự án thử nghiệm quy trình", new Guid("22222222-2222-2222-2222-222222222201"), null, new DateOnly(2027, 1, 1), "Nhap" }
                });

            migrationBuilder.InsertData(
                schema: "proj",
                table: "project_requirements",
                columns: new[] { "id", "headcount", "min_level", "project_id", "skill_id", "skill_name", "weight" },
                values: new object[,]
                {
                    { new Guid("77777777-7777-7777-7777-777777777701"), 2, 4, new Guid("55555555-5555-5555-5555-555555555501"), new Guid("33333333-3333-3333-3333-333333333301"), "C#", 5m },
                    { new Guid("77777777-7777-7777-7777-777777777702"), 2, 4, new Guid("55555555-5555-5555-5555-555555555501"), new Guid("33333333-3333-3333-3333-333333333302"), "ASP.NET Core", 5m },
                    { new Guid("77777777-7777-7777-7777-777777777703"), 1, 3, new Guid("55555555-5555-5555-5555-555555555501"), new Guid("33333333-3333-3333-3333-333333333303"), "SQL Server", 3m },
                    { new Guid("77777777-7777-7777-7777-777777777704"), 2, 3, new Guid("55555555-5555-5555-5555-555555555502"), new Guid("33333333-3333-3333-3333-333333333304"), "React", 4m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_project_requirements_project_id_skill_id",
                schema: "proj",
                table: "project_requirements",
                columns: new[] { "project_id", "skill_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_projects_code",
                schema: "proj",
                table: "projects",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_projects_project_manager_id_is_active",
                schema: "proj",
                table: "projects",
                columns: new[] { "project_manager_id", "is_active" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "project_requirements",
                schema: "proj");

            migrationBuilder.DropTable(
                name: "projects",
                schema: "proj");
        }
    }
}
