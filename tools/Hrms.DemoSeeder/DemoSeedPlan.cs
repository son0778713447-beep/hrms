using Hrms.Modules.Organization.Data;
using Hrms.Modules.Projects.Data;
using Hrms.Modules.Allocation.Data;
using Hrms.Shared.Contracts;

namespace Hrms.DemoSeeder;

public sealed record DemoSeedPlan(Guid BatchId, DateOnly Anchor, Department[] Departments,
    Employee[] Employees, Skill[] Skills, EmployeeSkill[] EmployeeSkills, Project[] Projects,
    ProjectRequirement[] Requirements, Assignment[] Assignments, LeaveRequest[] Leaves)
{
    public static Guid Id(Guid batch, int kind, int index)
    {
        var bytes = batch.ToByteArray();
        var suffix = BitConverter.GetBytes(checked(kind * 10000 + index));
        for (var i = 0; i < 4; i++) bytes[12 + i] ^= suffix[i];
        return new Guid(bytes);
    }

    public static DemoSeedPlan Build(Guid batchId, DateOnly date)
    {
        if (batchId == Guid.Empty) throw new ArgumentException("A nonempty batch ID is required.");
        var anchor = new DateOnly(date.Year, date.Month, 1);
        var stamp = new DateTimeOffset(anchor.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var prefix = "D" + batchId.ToString("N")[..10];
        var departments = Enumerable.Range(0, 6).Select(i => new Department { Id = Id(batchId, 1, i), Code = $"{prefix}-{i}", Name = new[] { "Phát triển phần mềm", "Đảm bảo chất lượng", "Quản lý sản phẩm", "Phân tích dữ liệu", "Vận hành hệ thống", "Thiết kế trải nghiệm" }[i] }).ToArray();
        string[] surnames = ["Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Đặng"];
        string[] names = ["Minh Anh", "Hoàng Nam", "Thu Hà", "Đức Huy", "Ngọc Linh", "Quang Minh", "Phương Thảo", "Gia Bảo", "Thanh Tâm", "Khánh An"];
        var employees = Enumerable.Range(0, 60).Select(i => new Employee {
            Id = Id(batchId, 2, i), Code = $"{prefix}E{i:00}", FullName = $"{surnames[i / 10]} {names[i % 10]}",
            DepartmentId = departments[i % 6].Id, PositionName = i < 3 ? "Project Manager" : i % 3 == 0 ? "Tester" : "Developer",
            JoinedDate = anchor.AddYears(-1).AddDays(-i * 7), IsActive = i != 59,
            Email = $"{prefix.ToLowerInvariant()}.nv{i:00}@example.test",
        }).ToArray();
        string[] catalog = ["C#", "ASP.NET Core", "SQL Server", "React", "TypeScript", "JavaScript", "HTML", "CSS", "Git", "Docker", "CI/CD", "Testing", "Playwright", "Figma", "Python", "Power BI", "Azure", "Linux", "REST API", "Scrum"];
        var skills = catalog.Select((s, i) => new Skill { Id = Id(batchId, 3, i), Name = $"{prefix} {s}" }).ToArray();
        var employeeSkills = employees.SelectMany((e, i) => Enumerable.Range(0, 4).Select(j => new EmployeeSkill {
            EmployeeId = e.Id, SkillId = skills[(i + j) % 20].Id, Level = 1 + (i + j) % 5, Years = 1 + i % 7, IsApproved = j != 3,
        })).ToArray();
        string[] projectNames = ["Cổng dịch vụ nhân sự An Phát", "Hệ thống quản lý kho Minh Long", "Nền tảng chăm sóc khách hàng Việt An", "Báo cáo điều hành Thiên Phúc", "Ứng dụng nhân viên Đại Việt", "Tự động hóa kiểm thử Thanh Bình", "Cổng đối tác thương mại Nam Việt", "Quản lý chuỗi cung ứng Hưng Thịnh", "Ứng dụng bán lẻ Phú Gia", "Nâng cấp nền tảng dữ liệu Đông Á", "Hệ thống đặt lịch An Khang", "Cổng đào tạo nội bộ Hải Đăng"];
        var projects = Enumerable.Range(0, 12).Select(i => new Project {
            Id = Id(batchId, 4, i), Code = $"{prefix}P{i:00}", Name = projectNames[i],
            ProjectManagerId = employees[i % 3].Id, StartDate = anchor.AddMonths(i == 8 ? 1 : -1), EndDate = anchor.AddMonths(i == 10 ? 0 : 3).AddDays(-1),
            Status = i < 8 ? ProjectStatus.DangChay : i == 8 ? ProjectStatus.Nhap : i == 9 ? ProjectStatus.TamDung : i == 10 ? ProjectStatus.DaDong : ProjectStatus.DaHuy,
            IsActive = i != 11, RequiredPositionName = i % 2 == 0 ? "Developer" : "Tester",
        }).ToArray();
        var requirements = projects.SelectMany((p, i) => Enumerable.Range(0, 3).Select(j => new ProjectRequirement {
            Id = Id(batchId, 5, i * 3 + j), ProjectId = p.Id, SkillId = skills[(i + j) % 20].Id,
            SkillName = skills[(i + j) % 20].Name, MinLevel = 2 + j % 2, Weight = 1 + j, Headcount = 4,
        })).ToArray();
        var assignments = new List<Assignment>();
        for (var i = 0; i < 48; i++)
        {
            for (var j = 0; j < 2; j++) assignments.Add(new Assignment {
                Id = Id(batchId, 6, i * 2 + j), EmployeeId = employees[i].Id, ProjectId = projects[(i + j) % 8].Id,
                AllocationPct = i % 8 == 0 ? (j == 0 ? 50 : 40) : i % 8 == 1 ? 50 : 20 + i % 4 * 5,
                FromDate = anchor, ToDate = anchor.AddMonths(1).AddDays(-1), CreatedAt = stamp,
                OverrideNote = i < 20 ? "System demo: fictional leave overlap acknowledged." : null,
                OverrideAt = i < 20 ? stamp : null, OverrideBy = i < 20 ? Guid.Empty : null,
            });
        }
        for (var i = 0; i < 4; i++) assignments.Add(new Assignment {
            Id = Id(batchId, 6, 96 + i), EmployeeId = employees[48 + i].Id, ProjectId = projects[i].Id,
            AllocationPct = 20, FromDate = anchor.AddMonths(-1), ToDate = anchor.AddDays(-1),
            IsActive = false, CreatedAt = stamp.AddMonths(-1), CancelledAt = stamp,
        });
        var leaves = Enumerable.Range(0, 20).Select(i => new LeaveRequest {
            Id = Id(batchId, 7, i), EmployeeId = employees[i].Id, FromDate = i == 0 ? anchor : anchor.AddDays(8 + i % 4),
            ToDate = i == 0 ? anchor.AddMonths(1).AddDays(-1) : anchor.AddDays(10 + i % 4),
            Status = i < 12 ? "DaDuyet" : i < 16 ? "ChoDuyet" : "TuChoi",
        }).ToArray();
        return new(batchId, anchor, departments, employees, skills, employeeSkills, projects, requirements, assignments.ToArray(), leaves);
    }
}

public sealed record SeedResult(bool AlreadyApplied, DateOnly Anchor, decimal DataMb, decimal LogMb);
