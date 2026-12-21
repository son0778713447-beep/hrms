using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
 
namespace Hrms.Modules.Projects.Data;
 
/// <summary>
/// Du lieu mau. Guid du an khop voi seed cua module Allocation,
/// Guid ky nang khop voi seed cua module Organization.
/// </summary>
internal static class SeedData
{
    private static readonly Guid P1 = Guid.Parse("55555555-5555-5555-5555-555555555501");
    private static readonly Guid P2 = Guid.Parse("55555555-5555-5555-5555-555555555502");
    private static readonly Guid P3 = Guid.Parse("55555555-5555-5555-5555-555555555503");
 
    private static readonly Guid Manager1 = Guid.Parse("22222222-2222-2222-2222-222222222201"); // NV001
    private static readonly Guid Manager2 = Guid.Parse("22222222-2222-2222-2222-222222222202"); // NV002
 
    private static readonly Guid Sk1 = Guid.Parse("33333333-3333-3333-3333-333333333301");
    private static readonly Guid Sk2 = Guid.Parse("33333333-3333-3333-3333-333333333302");
    private static readonly Guid Sk3 = Guid.Parse("33333333-3333-3333-3333-333333333303");
    private static readonly Guid Sk4 = Guid.Parse("33333333-3333-3333-3333-333333333304");
 
    public static void Apply(ModelBuilder b)
    {
        b.Entity<Project>().HasData(
            new Project
            {
                Id = P1,
                Code = "DA001",
                Name = "Hệ thống quản lý nhân sự",
                Status = ProjectStatus.DangChay,
                StartDate = new DateOnly(2026, 12, 1),
                EndDate = new DateOnly(2027, 3, 31),
                ProjectManagerId = Manager1,
                RequiredPositionName = null,
                IsActive = true
            },
            new Project
            {
                Id = P2,
                Code = "DA002",
                Name = "Cổng thông tin nội bộ",
                Status = ProjectStatus.DangChay,
                StartDate = new DateOnly(2026, 12, 15),
                EndDate = new DateOnly(2027, 2, 28),
                ProjectManagerId = Manager2,
                RequiredPositionName = "Lập trình viên backend",
                IsActive = true
            },
            new Project
            {
                Id = P3,
                Code = "DA003",
                Name = "Dự án thử nghiệm quy trình",
                Status = ProjectStatus.Nhap,
                StartDate = new DateOnly(2027, 1, 1),
                EndDate = new DateOnly(2027, 2, 28),
                ProjectManagerId = Manager1,
                RequiredPositionName = null,
                IsActive = true
            });
 
        b.Entity<ProjectRequirement>().HasData(
            new ProjectRequirement
            {
                Id = Guid.Parse("77777777-7777-7777-7777-777777777701"),
                ProjectId = P1, SkillId = Sk1, SkillName = "C#",
                MinLevel = 4, Weight = 5m, Headcount = 2
            },
            new ProjectRequirement
            {
                Id = Guid.Parse("77777777-7777-7777-7777-777777777702"),
                ProjectId = P1, SkillId = Sk2, SkillName = "ASP.NET Core",
                MinLevel = 4, Weight = 5m, Headcount = 2
            },
            new ProjectRequirement
            {
                Id = Guid.Parse("77777777-7777-7777-7777-777777777703"),
                ProjectId = P1, SkillId = Sk3, SkillName = "SQL Server",
                MinLevel = 3, Weight = 3m, Headcount = 1
            },
            new ProjectRequirement
            {
                Id = Guid.Parse("77777777-7777-7777-7777-777777777704"),
                ProjectId = P2, SkillId = Sk4, SkillName = "React",
                MinLevel = 3, Weight = 4m, Headcount = 2
            });
    }
}
