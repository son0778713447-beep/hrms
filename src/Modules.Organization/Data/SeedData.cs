using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Data;

/// <summary>
/// Du lieu mau cho moi truong phat trien. Di vao migration nen may nao
/// chay database update cung co dung bo nay.
/// </summary>
internal static class SeedData
{
    private static readonly Guid D1 = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid D2 = Guid.Parse("11111111-1111-1111-1111-111111111102");

    private static readonly Guid E1 = Guid.Parse("22222222-2222-2222-2222-222222222201");
    private static readonly Guid E2 = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid E3 = Guid.Parse("22222222-2222-2222-2222-222222222203");
    private static readonly Guid E4 = Guid.Parse("22222222-2222-2222-2222-222222222204");
    private static readonly Guid E5 = Guid.Parse("22222222-2222-2222-2222-222222222205");
    private static readonly Guid E6 = Guid.Parse("22222222-2222-2222-2222-222222222206");

    private static readonly Guid S1 = Guid.Parse("33333333-3333-3333-3333-333333333301");
    private static readonly Guid S2 = Guid.Parse("33333333-3333-3333-3333-333333333302");
    private static readonly Guid S3 = Guid.Parse("33333333-3333-3333-3333-333333333303");
    private static readonly Guid S4 = Guid.Parse("33333333-3333-3333-3333-333333333304");
    private static readonly Guid S5 = Guid.Parse("33333333-3333-3333-3333-333333333305");
    private static readonly Guid S6 = Guid.Parse("33333333-3333-3333-3333-333333333306");
    private static readonly Guid S7 = Guid.Parse("33333333-3333-3333-3333-333333333307");
    private static readonly Guid S8 = Guid.Parse("33333333-3333-3333-3333-333333333308");

    public static void Apply(ModelBuilder b)
    {
        b.Entity<Department>().HasData(
            new Department
            { Id = D1, Code = "CNTT", Name = "Phòng Công nghệ thông tin", IsActive = true },
            new Department
            { Id = D2, Code = "KT", Name = "Phòng Kế toán", IsActive = true });

        b.Entity<Skill>().HasData(
            new Skill { Id = S1, Name = "C#" },
            new Skill { Id = S2, Name = "ASP.NET Core" },
            new Skill { Id = S3, Name = "SQL Server" },
            new Skill { Id = S4, Name = "React" },
            new Skill { Id = S5, Name = "TypeScript" },
            new Skill { Id = S6, Name = "Phân tích nghiệp vụ" },
            new Skill { Id = S7, Name = "Kiểm thử" },
            new Skill { Id = S8, Name = "DevOps" });

        b.Entity<Employee>().HasData(
            new Employee
            {
                Id = E1,
                Code = "NV001",
                FullName = "Nguyễn Trường Sơn",
                DepartmentId = D1,
                PositionName = "Nhóm trưởng kỹ thuật",
                IsActive = true,
                Email = "nv001@hrms.local",
                Phone = "0900000001",
                JoinedDate = new DateOnly(2023, 3, 1)
            },
            new Employee
            {
                Id = E2,
                Code = "NV002",
                FullName = "Trần Nhật An",
                DepartmentId = D1,
                PositionName = "Lập trình viên backend",
                IsActive = true,
                Email = "nv002@hrms.local",
                Phone = "0900000002",
                JoinedDate = new DateOnly(2024, 6, 15)
            },
            new Employee
            {
                Id = E3,
                Code = "NV003",
                FullName = "Lê Hoàng Quân",
                DepartmentId = D1,
                PositionName = "Lập trình viên full-stack",
                IsActive = true,
                Email = "nv003@hrms.local",
                Phone = "0900000003",
                JoinedDate = new DateOnly(2024, 9, 2)
            },
            new Employee
            {
                Id = E4,
                Code = "NV004",
                FullName = "Phạm Minh Châu",
                DepartmentId = D1,
                PositionName = "Chuyên viên phân tích nghiệp vụ",
                IsActive = true,
                Email = "nv004@hrms.local",
                Phone = "0900000004",
                JoinedDate = new DateOnly(2022, 1, 10)
            },
            new Employee
            {
                Id = E5,
                Code = "NV005",
                FullName = "Võ Thị Hồng",
                DepartmentId = D2,
                PositionName = "Kế toán tổng hợp",
                IsActive = true,
                Email = "nv005@hrms.local",
                Phone = "0900000005",
                JoinedDate = new DateOnly(2021, 8, 20)
            },
            new Employee
            {
                Id = E6,
                Code = "NV006",
                FullName = "Đặng Quốc Bảo",
                DepartmentId = D2,
                PositionName = "Kế toán viên",
                IsActive = false,
                Email = "nv006@hrms.local",
                Phone = "0900000006",
                JoinedDate = new DateOnly(2020, 5, 5)
            });

        b.Entity<EmployeeSkill>().HasData(
            new EmployeeSkill
            { EmployeeId = E1, SkillId = S1, Level = 5, Years = 4.0m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E1, SkillId = S2, Level = 5, Years = 4.0m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E1, SkillId = S3, Level = 4, Years = 3.0m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E2, SkillId = S1, Level = 4, Years = 2.0m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E2, SkillId = S3, Level = 3, Years = 2.0m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E2, SkillId = S7, Level = 3, Years = 1.5m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E3, SkillId = S4, Level = 4, Years = 2.5m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E3, SkillId = S5, Level = 4, Years = 2.5m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E3, SkillId = S2, Level = 3, Years = 2.0m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E4, SkillId = S6, Level = 5, Years = 5.0m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E4, SkillId = S7, Level = 4, Years = 3.0m, IsApproved = true },
            new EmployeeSkill
            { EmployeeId = E5, SkillId = S6, Level = 3, Years = 4.0m, IsApproved = false });

        b.Entity<LeaveRequest>().HasData(
            new LeaveRequest
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444401"),
                EmployeeId = E2,
                FromDate = new DateOnly(2026, 12, 10),
                ToDate = new DateOnly(2026, 12, 12),
                Status = "DaDuyet"
            },
            new LeaveRequest
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444402"),
                EmployeeId = E3,
                FromDate = new DateOnly(2026, 12, 20),
                ToDate = new DateOnly(2026, 12, 25),
                Status = "ChoDuyet"
            },
            // Don da duyet nam trong khoang cua du an dang chay, de BR-08
            // co ca duong: NV002 nghi truoc khi DA002 mo nen khong dung duoc.
            new LeaveRequest
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444403"),
                EmployeeId = E4,
                FromDate = new DateOnly(2026, 12, 20),
                ToDate = new DateOnly(2026, 12, 22),
                Status = "DaDuyet"
            });
    }
}
