using Hrms.Modules.Reporting.Dashboard;
using Hrms.Shared.Contracts;

namespace Hrms.Reporting.Tests;

internal static class Ids
{
    public static readonly Guid A = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01");
    public static readonly Guid B = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa02");
    public static readonly Guid C = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa03");
    public static readonly Guid D = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa04");
    public static readonly Guid Pm = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa05");
    public static readonly Guid Other = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa06");

    public static readonly Guid P1 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01");
    public static readonly Guid P2 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb02");
    public static readonly Guid P3 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb03");

    public static readonly Guid DeptCntt = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddd01");
    public static readonly Guid DeptKt = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddd02");
}

internal sealed record FakeAssignment(Guid ProjectId, decimal Percent);

/// <summary>Bo du lieu co dinh cua T4-Q3, khac seed that.</summary>
internal static class DashboardFixture
{
    public static readonly DateOnly From = new(2026, 12, 1);
    public static readonly DateOnly To = new(2026, 12, 31);

    public static DashboardService CreateService() => new(
        new FakeEmployeeLookup(Employees()),
        new FakeProjectLookup(Projects()),
        new FakeAllocationLookup(Assignments()),
        new FakeRequirementLookup(Requirements()));

    private static IReadOnlyList<EmployeeSnapshot> Employees() =>
    [
        new(Ids.A, "NV-A", "Nguyen Van A", Ids.DeptCntt, "CNTT", "Dev",
            true, new DateOnly(2020, 1, 1)),
        new(Ids.B, "NV-B", "Tran Thi B", Ids.DeptCntt, "CNTT", "Dev",
            true, new DateOnly(2021, 1, 1)),
        new(Ids.C, "NV-C", "Le Van C", Ids.DeptKt, "KT", "Ke toan",
            true, new DateOnly(2022, 1, 1)),
        new(Ids.D, "NV-D", "Pham Thi D", Ids.DeptKt, "KT", "Ke toan",
            true, new DateOnly(2023, 1, 1)),
    ];

    private static IReadOnlyList<ProjectSnapshot> Projects() =>
    [
        new(Ids.P1, "P1", "Du an 1", ProjectStatus.DangChay,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31),
            Ids.Other, null, true),
        new(Ids.P2, "P2", "Du an 2", ProjectStatus.DangChay,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31),
            Ids.Pm, null, true),
        new(Ids.P3, "P3", "Du an 3", ProjectStatus.Nhap,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31),
            Ids.Other, null, true),
    ];

    private static IReadOnlyDictionary<Guid, IReadOnlyList<FakeAssignment>> Assignments() =>
        new Dictionary<Guid, IReadOnlyList<FakeAssignment>>
        {
            [Ids.A] = [new FakeAssignment(Ids.P1, 120m)],
            [Ids.B] = [new FakeAssignment(Ids.P1, 60m)],
            [Ids.C] = [new FakeAssignment(Ids.P2, 95m)],
            [Ids.D] = [],
        };

    private static IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>
        Requirements() => new Dictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>
        {
            [Ids.P1] =
            [
                new ProjectRequirementSnapshot(
                    Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc01"),
                    "C#", 3, 5m, 2),
            ],
            [Ids.P2] =
            [
                new ProjectRequirementSnapshot(
                    Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc02"),
                    "React", 3, 5m, 2),
                new ProjectRequirementSnapshot(
                    Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc03"),
                    "SQL", 2, 3m, 1),
            ],
            [Ids.P3] = [],
        };
}

internal sealed class FakeEmployeeLookup(IReadOnlyList<EmployeeSnapshot> staff)
    : IEmployeeLookup
{
    public Task<EmployeeSnapshot?> GetAsync(Guid id, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<IReadOnlyList<EmployeeSnapshot>> GetActiveAsync(
        CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<EmployeeSnapshot>>(
            staff.Where(e => e.IsActive).ToList());

    public Task<IReadOnlyList<EmployeeSnapshot>> GetManyAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        var set = ids.ToHashSet();
        return Task.FromResult<IReadOnlyList<EmployeeSnapshot>>(
            staff.Where(e => set.Contains(e.Id)).ToList());
    }
}

internal sealed class FakeProjectLookup(IReadOnlyList<ProjectSnapshot> projects)
    : IProjectLookup
{
    public Task<ProjectSnapshot?> GetAsync(Guid id, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<IReadOnlyList<ProjectSnapshot>> GetActiveAsync(
        CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<ProjectSnapshot>>(
            projects.Where(p => p.IsActive).ToList());

    public Task<IReadOnlyList<ProjectSnapshot>> GetByManagerAsync(
        Guid managerId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<ProjectSnapshot>>(
            projects.Where(p => p.ProjectManagerId == managerId && p.IsActive).ToList());
}

internal sealed class FakeAllocationLookup(
    IReadOnlyDictionary<Guid, IReadOnlyList<FakeAssignment>> rows)
    : IAllocationLookup
{
    public Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetWorkloadAsync(
        IReadOnlyCollection<Guid> employeeIds, DateOnly from, DateOnly to,
        CancellationToken ct = default)
    {
        var result = employeeIds.Distinct()
            .ToDictionary(id => id, SnapshotOf);
        return Task.FromResult<IReadOnlyDictionary<Guid, WorkloadSnapshot>>(result);
    }

    public Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetProjectWorkloadAsync(
        Guid projectId, DateOnly from, DateOnly to, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<Guid, WorkloadSnapshot>>>
        GetWorkloadForProjectsAsync(
            IReadOnlyCollection<Guid> projectIds, DateOnly from, DateOnly to,
            CancellationToken ct = default)
    {
        var result = new Dictionary<Guid, IReadOnlyDictionary<Guid, WorkloadSnapshot>>();
        foreach (var projectId in projectIds.Distinct())
        {
            result[projectId] = rows
                .Where(kv => kv.Value.Any(a => a.ProjectId == projectId))
                .ToDictionary(kv => kv.Key, kv => SnapshotOf(kv.Key));
        }

        return Task.FromResult<
            IReadOnlyDictionary<Guid, IReadOnlyDictionary<Guid, WorkloadSnapshot>>>(result);
    }

    private WorkloadSnapshot SnapshotOf(Guid employeeId)
    {
        if (!rows.TryGetValue(employeeId, out var slices) || slices.Count == 0)
            return new WorkloadSnapshot(0m, WorkloadLevel.Normal, []);

        var total = slices.Sum(s => s.Percent);
        var briefs = slices
            .Select(s => new AssignmentBrief(
                Guid.Empty, s.ProjectId, s.Percent,
                DashboardFixture.From, DashboardFixture.To))
            .ToList();

        return new WorkloadSnapshot(total, LevelOf(total), briefs);
    }

    private static WorkloadLevel LevelOf(decimal total)
        => total > 100m ? WorkloadLevel.Overload
         : total >= 90m ? WorkloadLevel.Warning
         : WorkloadLevel.Normal;
}

internal sealed class FakeRequirementLookup(
    IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>> byProject)
    : IProjectRequirementLookup
{
    public Task<IReadOnlyList<ProjectRequirementSnapshot>> GetRequirementsAsync(
        Guid projectId, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>>
        GetRequirementsAsync(
            IReadOnlyCollection<Guid> projectIds, CancellationToken ct = default)
    {
        var result = projectIds.Distinct().ToDictionary(
            id => id,
            id => byProject.TryGetValue(id, out var list)
                ? list
                : (IReadOnlyList<ProjectRequirementSnapshot>)[]);

        return Task.FromResult<
            IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>>(result);
    }
}
