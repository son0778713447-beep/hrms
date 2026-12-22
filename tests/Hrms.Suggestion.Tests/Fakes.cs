using Hrms.Shared.Contracts;

namespace Hrms.Suggestion.Tests;

internal static class Sid
{
    public static readonly Guid A = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01");
    public static readonly Guid B = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa02");
    public static readonly Guid C = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa03");
    public static readonly Guid D = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa04");
    public static readonly Guid PmEmp = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa05");
    public static readonly Guid OtherPm = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa06");

    public static readonly Guid P1 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01");
    public static readonly Guid P2 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb02");
    public static readonly Guid P3 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb03");

    public static readonly Guid SkCs = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc01");
    public static readonly Guid SkSql = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc02");
}

/// <summary>
/// Bo du lieu co dinh cua T5-A5 va cac lookup gia co dem so lan goi.
/// P2 do PmEmp quan ly, dang chay, can vai tro "Dev", yeu cau C# (weight 5) va SQL (weight 3).
/// Anh: du ky nang, tai 0.  Binh: thieu SQL, tai 60.  Cuong: du ky nang, tai 96 (bi loai F-06).
/// Dung: du ky nang, tai 0, nghi 3 ngay trong khoang.
/// </summary>
internal sealed class World
{
    public List<EmployeeSnapshot> Staff { get; } =
    [
        Emp(Sid.A, "Anh"),
        Emp(Sid.B, "Binh"),
        Emp(Sid.C, "Cuong"),
        Emp(Sid.D, "Dung"),
    ];

    public List<ProjectSnapshot> Projects { get; } =
    [
        Proj(Sid.P1, "P1", ProjectStatus.DangChay, Sid.OtherPm, "Dev"),
        Proj(Sid.P2, "P2", ProjectStatus.DangChay, Sid.PmEmp, "Dev"),
        Proj(Sid.P3, "P3", ProjectStatus.Nhap, Sid.OtherPm, "Dev"),
    ];

    public Dictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>> Reqs { get; } = new()
    {
        [Sid.P2] = new ProjectRequirementSnapshot[]
        {
            new(Sid.SkCs, "C#", 3, 5m, 1),
            new(Sid.SkSql, "SQL Server", 3, 3m, 1),
        },
    };

    public Dictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>> SkillData { get; } = new()
    {
        [Sid.A] = BothSkills(),
        [Sid.B] = new[] { new EmployeeSkillSnapshot(Sid.SkCs, "C#", 3, 5m) },
        [Sid.C] = BothSkills(),
        [Sid.D] = BothSkills(),
    };

    public Dictionary<Guid, decimal> Load { get; } = new()
    {
        [Sid.B] = 60m,
        [Sid.C] = 96m,
    };

    public Dictionary<Guid, IReadOnlyList<DateOnly>> LeaveData { get; } = new()
    {
        [Sid.D] = new[]
        {
            new DateOnly(2026, 12, 10),
            new DateOnly(2026, 12, 11),
            new DateOnly(2026, 12, 12),
        },
    };

    public FakeEmployees Employees { get; }
    public FakeSkills Skills { get; }
    public FakeAllocations Allocations { get; }
    public FakeLeaves Leaves { get; }
    public Hrms.Modules.Suggestion.Services.SuggestionService Service { get; }

    public World()
    {
        Employees = new FakeEmployees(Staff);
        Skills = new FakeSkills(SkillData);
        Allocations = new FakeAllocations(Load);
        Leaves = new FakeLeaves(LeaveData);
        Service = new Hrms.Modules.Suggestion.Services.SuggestionService(
            new FakeProjects(Projects), new FakeRequirements(Reqs),
            Employees, Skills, Allocations, Leaves);
    }

    public static EmployeeSnapshot Emp(Guid id, string name, string position = "Dev")
        => new(id, "NV-" + name, name, Guid.Empty, "CNTT", position,
               true, new DateOnly(2022, 1, 1));

    private static ProjectSnapshot Proj(
        Guid id, string code, ProjectStatus status, Guid manager, string? role)
        => new(id, code, "Du an " + code, status,
               new DateOnly(2026, 1, 1), new DateOnly(2027, 12, 31), manager, role, true);

    private static EmployeeSkillSnapshot[] BothSkills() =>
    [
        new(Sid.SkCs, "C#", 3, 5m),
        new(Sid.SkSql, "SQL Server", 3, 5m),
    ];
}

internal sealed class FakeEmployees(IReadOnlyList<EmployeeSnapshot> staff) : IEmployeeLookup
{
    public int ActiveCalls;

    public Task<EmployeeSnapshot?> GetAsync(Guid id, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<IReadOnlyList<EmployeeSnapshot>> GetActiveAsync(CancellationToken ct = default)
    {
        ActiveCalls++;
        return Task.FromResult<IReadOnlyList<EmployeeSnapshot>>(
            staff.Where(e => e.IsActive).ToList());
    }

    public Task<IReadOnlyList<EmployeeSnapshot>> GetManyAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
        => throw new NotSupportedException();
}

internal sealed class FakeProjects(IReadOnlyList<ProjectSnapshot> projects) : IProjectLookup
{
    public Task<ProjectSnapshot?> GetAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(projects.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<ProjectSnapshot>> GetActiveAsync(CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<IReadOnlyList<ProjectSnapshot>> GetByManagerAsync(
        Guid managerId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<ProjectSnapshot>>(
            projects.Where(p => p.ProjectManagerId == managerId && p.IsActive).ToList());
}

internal sealed class FakeRequirements(
    IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>> data)
    : IProjectRequirementLookup
{
    public Task<IReadOnlyList<ProjectRequirementSnapshot>> GetRequirementsAsync(
        Guid projectId, CancellationToken ct = default)
        => Task.FromResult(data.TryGetValue(projectId, out var list)
            ? list
            : (IReadOnlyList<ProjectRequirementSnapshot>)[]);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>>
        GetRequirementsAsync(IReadOnlyCollection<Guid> projectIds, CancellationToken ct = default)
        => throw new NotSupportedException();
}

/// <summary>Ham lay ky nang tung nguoi nem loi: neu service goi N lan thi test do ngay.</summary>
internal sealed class FakeSkills(
    IReadOnlyDictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>> data) : IEmployeeSkillLookup
{
    public int BatchCalls;

    public Task<IReadOnlyList<EmployeeSkillSnapshot>> GetSkillsAsync(
        Guid employeeId, CancellationToken ct = default)
        => throw new NotSupportedException("Goi tung nguoi la N+1");

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>>> GetSkillsAsync(
        IReadOnlyCollection<Guid> employeeIds, CancellationToken ct = default)
    {
        BatchCalls++;
        var result = employeeIds.Distinct().ToDictionary(
            id => id,
            id => data.TryGetValue(id, out var list)
                ? list
                : (IReadOnlyList<EmployeeSkillSnapshot>)[]);
        return Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>>>(result);
    }
}

internal sealed class FakeAllocations(IReadOnlyDictionary<Guid, decimal> load) : IAllocationLookup
{
    public int Calls;
    public int ProjectCalls;
    public Dictionary<Guid, HashSet<Guid>> Members { get; } = new();

    public Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetWorkloadAsync(
        IReadOnlyCollection<Guid> employeeIds, DateOnly from, DateOnly to,
        CancellationToken ct = default)
    {
        Calls++;
        var result = employeeIds.Distinct().ToDictionary(id => id, id =>
        {
            var total = load.TryGetValue(id, out var v) ? v : 0m;
            var level = total > 100m ? WorkloadLevel.Overload
                      : total >= 90m ? WorkloadLevel.Warning
                      : WorkloadLevel.Normal;
            return new WorkloadSnapshot(total, level, []);
        });
        return Task.FromResult<IReadOnlyDictionary<Guid, WorkloadSnapshot>>(result);
    }

    public Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetProjectWorkloadAsync(
        Guid projectId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        ProjectCalls++;
        var members = Members.TryGetValue(projectId, out var set) ? set : new HashSet<Guid>();
        var result = members.ToDictionary(id => id, id =>
        {
            // Thanh vien luon co tai lon hon 0.
            var total = load.TryGetValue(id, out var v) && v > 0m ? v : 40m;
            return new WorkloadSnapshot(total, WorkloadLevel.Normal, []);
        });
        return Task.FromResult<IReadOnlyDictionary<Guid, WorkloadSnapshot>>(result);
    }
}

internal sealed class FakeLeaves(IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>> data) : ILeaveLookup
{
    public int Calls;

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>> GetApprovedLeaveDaysAsync(
        IReadOnlyCollection<Guid> employeeIds, DateOnly from, DateOnly to,
        CancellationToken ct = default)
    {
        Calls++;
        var result = employeeIds.Distinct().ToDictionary(
            id => id,
            id => data.TryGetValue(id, out var list)
                ? list
                : (IReadOnlyList<DateOnly>)[]);
        return Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>>(result);
    }
}

