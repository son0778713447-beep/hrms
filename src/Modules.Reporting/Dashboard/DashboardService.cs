using Hrms.Shared.Contracts;

namespace Hrms.Modules.Reporting.Dashboard;

/// <summary>Gop so lieu dashboard tu lookup cua Organization, Projects va Allocation.</summary>
public sealed class DashboardService(
    IEmployeeLookup employees,
    IProjectLookup projects,
    IAllocationLookup allocation,
    IProjectRequirementLookup requirements)
{
    private const int TopSize = 5;

    private static readonly WorkloadSnapshot NoWorkload =
        new(0m, WorkloadLevel.Normal, []);

    /// <summary>Admin: moi nhan vien IsActive, moi du an IsActive.</summary>
    public async Task<DashboardSummary> GetForAdminAsync(
        DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var staff = await employees.GetActiveAsync(ct);
        var scopeProjects = await projects.GetActiveAsync(ct);

        var workloads = await allocation.GetWorkloadAsync(
            staff.Select(e => e.Id).ToList(), from, to, ct);

        var members = ProjectMembers(workloads, scopeProjects.Select(p => p.Id));
        var required = await RequirementsAsync(scopeProjects, ct);

        return Build(staff, scopeProjects, workloads, members, required,
            includeShortProjects: true, from, to);
    }

    /// <summary>PM: du an minh quan ly (emp_id), nhan vien trong cac du an do.</summary>
    public async Task<DashboardSummary> GetForManagerAsync(
        Guid managerEmployeeId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var scopeProjects = await projects.GetByManagerAsync(managerEmployeeId, ct);

        var perProject = await allocation.GetWorkloadForProjectsAsync(
            scopeProjects.Select(p => p.Id).ToList(), from, to, ct);

        var workloads = new Dictionary<Guid, WorkloadSnapshot>();
        var members = new Dictionary<Guid, IReadOnlyList<Guid>>();
        foreach (var (projectId, people) in perProject)
        {
            members[projectId] = people.Keys.ToList();
            foreach (var (employeeId, snapshot) in people)
                workloads[employeeId] = snapshot;
        }

        var staff = await employees.GetManyAsync(workloads.Keys.ToList(), ct);
        var required = await RequirementsAsync(scopeProjects, ct);

        return Build(staff, scopeProjects, workloads, members, required,
            includeShortProjects: true, from, to);
    }

    /// <summary>Employee: chi chinh minh, du an minh co phan cong trong khoang.</summary>
    public async Task<DashboardSummary> GetForEmployeeAsync(
        Guid employeeId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var workloads = await allocation.GetWorkloadAsync([employeeId], from, to, ct);

        var mine = workloads.TryGetValue(employeeId, out var snapshot)
            ? snapshot.Assignments.Select(a => a.ProjectId).Distinct().ToHashSet()
            : [];

        var scopeProjects = (await projects.GetActiveAsync(ct))
            .Where(p => mine.Contains(p.Id))
            .ToList();

        var staff = await employees.GetManyAsync([employeeId], ct);

        // "Du an thieu nguoi" khong co nghia voi mot ca nhan.
        return Build(staff, scopeProjects, workloads,
            new Dictionary<Guid, IReadOnlyList<Guid>>(),
            new Dictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>(),
            includeShortProjects: false, from, to);
    }

    /// <summary>Admin: moi nhan vien IsActive, loc theo phong ban sau scope.</summary>
    public async Task<UtilizationReport> GetUtilizationForAdminAsync(
        DateOnly from, DateOnly to, Guid? departmentId, CancellationToken ct = default)
    {
        var staff = await employees.GetActiveAsync(ct);
        var workloads = await allocation.GetWorkloadAsync(
            staff.Select(e => e.Id).ToList(), from, to, ct);

        var scopeProjects = await projects.GetActiveAsync(ct);
        var activeProjects = scopeProjects.Count(p => p.IsActive && p.Status == ProjectStatus.DangChay);

        return BuildUtilization(staff, workloads, departmentId, activeProjects, from, to);
    }

    /// <summary>PM: nhan vien thuoc du an minh quan ly, loc theo phong ban sau scope.</summary>
    public async Task<UtilizationReport> GetUtilizationForManagerAsync(
        Guid managerEmployeeId, DateOnly from, DateOnly to, Guid? departmentId,
        CancellationToken ct = default)
    {
        var scopeProjects = await projects.GetByManagerAsync(managerEmployeeId, ct);

        var perProject = await allocation.GetWorkloadForProjectsAsync(
            scopeProjects.Select(p => p.Id).ToList(), from, to, ct);

        var workloads = new Dictionary<Guid, WorkloadSnapshot>();
        foreach (var (_, people) in perProject)
        {
            foreach (var (employeeId, snapshot) in people)
                workloads[employeeId] = snapshot;
        }

        var staff = await employees.GetManyAsync(workloads.Keys.ToList(), ct);
        var activeProjects = scopeProjects.Count(p => p.IsActive && p.Status == ProjectStatus.DangChay);

        return BuildUtilization(staff, workloads, departmentId, activeProjects, from, to);
    }

    /// <summary>Employee: chi chinh minh, loc theo phong ban sau scope.</summary>
    public async Task<UtilizationReport> GetUtilizationForEmployeeAsync(
        Guid employeeId, DateOnly from, DateOnly to, Guid? departmentId,
        CancellationToken ct = default)
    {
        var workloads = await allocation.GetWorkloadAsync([employeeId], from, to, ct);

        var mine = workloads.TryGetValue(employeeId, out var snapshot)
            ? snapshot.Assignments.Select(a => a.ProjectId).Distinct().ToHashSet()
            : [];

        var scopeProjects = (await projects.GetActiveAsync(ct))
            .Where(p => mine.Contains(p.Id))
            .ToList();

        var staff = await employees.GetManyAsync([employeeId], ct);
        var activeProjects = scopeProjects.Count(p => p.IsActive && p.Status == ProjectStatus.DangChay);

        return BuildUtilization(staff, workloads, departmentId, activeProjects, from, to);
    }

    private static UtilizationReport BuildUtilization(
        IReadOnlyList<EmployeeSnapshot> staff,
        IReadOnlyDictionary<Guid, WorkloadSnapshot> workloads,
        Guid? departmentId,
        int activeProjects,
        DateOnly from, DateOnly to)
    {
        var rows = staff
            .Where(e => departmentId is null || e.DepartmentId == departmentId.Value)
            .Select(e =>
            {
                var workload = workloads.TryGetValue(e.Id, out var w) ? w : NoWorkload;
                return new UtilizationRow(
                    e.Id, e.Code, e.FullName, e.DepartmentName,
                    workload.TotalPercent, workload.Level, workload.Assignments.Count)
                {
                    AveragePercent = workload.AveragePercent
                };
            })
            .ToList();

        var total = rows.Count;
        var overloaded = rows.Count(r => r.Level == WorkloadLevel.Overload);
        var avg = total == 0
            ? 0m
            : Round1(rows.Sum(r => r.AveragePercent) / total);

        return new UtilizationReport(
            DateTimeOffset.UtcNow,
            new DashboardRange(from, to),
            departmentId,
            rows,
            new DashboardKpis(total, overloaded, avg, activeProjects));
    }

    private static DashboardSummary Build(
        IReadOnlyList<EmployeeSnapshot> staff,
        IReadOnlyList<ProjectSnapshot> scopeProjects,
        IReadOnlyDictionary<Guid, WorkloadSnapshot> workloads,
        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> members,
        IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>> required,
        bool includeShortProjects,
        DateOnly from, DateOnly to)
    {
        var rows = staff
            .Select(e => new
            {
                Employee = e,
                Workload = workloads.TryGetValue(e.Id, out var w) ? w : NoWorkload
            })
            .ToList();

        var total = rows.Count;
        var overloaded = rows.Count(r => r.Workload.Level == WorkloadLevel.Overload);
        var avg = total == 0
            ? 0m
            : Round1(rows.Sum(r => r.Workload.AveragePercent) / total);

        var distribution = new LoadDistribution(
            rows.Count(r => r.Workload.Level == WorkloadLevel.Normal),
            rows.Count(r => r.Workload.Level == WorkloadLevel.Warning),
            rows.Count(r => r.Workload.Level == WorkloadLevel.Overload));

        var byDepartment = rows
            .GroupBy(r => r.Employee.DepartmentName)
            .Select(g => new DepartmentLoad(
                g.Key,
                g.Count(),
                Round1(g.Sum(r => r.Workload.AveragePercent) / g.Count())))
            .OrderByDescending(d => d.AvgUtilization)
            .ToList();

        var top = rows
            .OrderByDescending(r => r.Workload.TotalPercent)
            .ThenBy(r => r.Employee.FullName, StringComparer.Ordinal)
            .Take(TopSize)
            .Select(r => new OverloadedEmployee(
                r.Employee.Id,
                r.Employee.FullName,
                r.Employee.DepartmentName,
                r.Workload.TotalPercent,
                r.Workload.Level))
            .ToList();

        var shortage = new List<ShortProject>();
        if (includeShortProjects)
        {
            foreach (var p in scopeProjects.Where(p => p.IsActive && p.Status == ProjectStatus.DangChay))
            {
                var headcount = required.TryGetValue(p.Id, out var list)
                    ? list.Sum(x => x.Headcount)
                    : 0;
                var assigned = members.TryGetValue(p.Id, out var ids) ? ids.Count : 0;
                var missing = Math.Max(0, headcount - assigned);

                if (missing > 0)
                    shortage.Add(new ShortProject(
                        p.Id, p.Code, p.Name, headcount, assigned, missing));
            }

            shortage = shortage
                .OrderByDescending(s => s.Missing)
                .ThenBy(s => s.ProjectCode, StringComparer.Ordinal)
                .Take(TopSize)
                .ToList();
        }

        var activeProjects = scopeProjects.Count(p => p.IsActive && p.Status == ProjectStatus.DangChay);

        return new DashboardSummary(
            DateTimeOffset.UtcNow,
            new DashboardRange(from, to),
            new DashboardKpis(total, overloaded, avg, activeProjects),
            distribution,
            byDepartment,
            top,
            shortage);
    }

    private async Task<IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>>
        RequirementsAsync(IReadOnlyList<ProjectSnapshot> scopeProjects, CancellationToken ct)
    {
        var ids = scopeProjects
            .Where(p => p.IsActive && p.Status == ProjectStatus.DangChay)
            .Select(p => p.Id)
            .ToList();

        return ids.Count == 0
            ? new Dictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>()
            : await requirements.GetRequirementsAsync(ids, ct);
    }

    /// <summary>projectId -> nhan vien co phan cong hieu luc trong khoang, khong trung.</summary>
    private static Dictionary<Guid, IReadOnlyList<Guid>> ProjectMembers(
        IReadOnlyDictionary<Guid, WorkloadSnapshot> workloads,
        IEnumerable<Guid> scopeProjectIds)
    {
        var allowed = scopeProjectIds.ToHashSet();

        return workloads
            .SelectMany(kv => kv.Value.Assignments
                .Where(a => allowed.Contains(a.ProjectId))
                .Select(a => (a.ProjectId, EmployeeId: kv.Key)))
            .GroupBy(x => x.ProjectId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<Guid>)g.Select(x => x.EmployeeId).Distinct().ToList());
    }

    private static decimal Round1(decimal value)
        => Math.Round(value, 1, MidpointRounding.AwayFromZero);
}
