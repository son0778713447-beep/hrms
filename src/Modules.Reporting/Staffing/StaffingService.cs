using Hrms.Modules.Reporting.Dashboard;
using Hrms.Shared.Contracts;

namespace Hrms.Modules.Reporting.Staffing;

public sealed record BenchRow(Guid EmployeeId, string EmployeeCode, string FullName,
    string DepartmentName, string PositionName, decimal TotalPercent, WorkloadLevel Level,
    IReadOnlyList<EmployeeSkillSnapshot> Skills, int ActiveProjectCount);
public sealed record BenchReport(DateTimeOffset CalculatedAt, DashboardRange Range,
    decimal MaxPercent, IReadOnlyList<BenchRow> Rows);
public sealed record StaffingRequirement(Guid SkillId, string SkillName, int MinLevel,
    int Headcount, int Matched, int Missing);
public sealed record StaffingProject(Guid ProjectId, string ProjectCode, string ProjectName,
    ProjectStatus Status, int Required, int Assigned, int Missing,
    IReadOnlyList<StaffingRequirement> Requirements);
public sealed record StaffingReport(DateTimeOffset CalculatedAt, DashboardRange Range,
    IReadOnlyList<StaffingProject> Projects);

public sealed class StaffingService(
    IEmployeeLookup employees, IEmployeeSkillLookup skills,
    IAllocationLookup allocation, IProjectRequirementLookup requirements)
{
    public async Task<BenchReport> BenchAsync(DateOnly from, DateOnly to,
        decimal maxPercent, Guid? departmentId, CancellationToken ct = default,
        IReadOnlyCollection<Guid>? allowedEmployeeIds = null)
    {
        var staff = (await employees.GetActiveAsync(ct))
            .Where(e => e.IsActive && (departmentId is null || e.DepartmentId == departmentId))
            .Where(e => allowedEmployeeIds is null || allowedEmployeeIds.Contains(e.Id))
            .ToList();
        var ids = staff.Select(e => e.Id).ToList();
        var loads = await allocation.GetWorkloadAsync(ids, from, to, ct);
        var skillMap = await skills.GetSkillsAsync(ids, ct);
        var rows = staff.Select(e =>
        {
            var load = loads.TryGetValue(e.Id, out var found)
                ? found : new WorkloadSnapshot(0, WorkloadLevel.Normal, []);
            return new BenchRow(e.Id, e.Code, e.FullName, e.DepartmentName, e.PositionName,
                load.TotalPercent, load.Level,
                skillMap.TryGetValue(e.Id, out var list) ? list : [],
                load.Assignments.Select(a => a.ProjectId).Distinct().Count());
        }).Where(r => r.TotalPercent < maxPercent)
            .OrderBy(r => r.TotalPercent).ThenBy(r => r.EmployeeCode, StringComparer.Ordinal)
            .ToList();
        return new(DateTimeOffset.UtcNow, new(from, to), maxPercent, rows);
    }

    public async Task<StaffingReport> StaffingAsync(IReadOnlyList<ProjectSnapshot> projects,
        DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var ids = projects.Select(p => p.Id).ToList();
        var members = await allocation.GetWorkloadForProjectsAsync(ids, from, to, ct);
        var needed = await requirements.GetRequirementsAsync(ids, ct);
        var employeeIds = members.Values.SelectMany(m => m.Keys).Distinct().ToList();
        var skillMap = await skills.GetSkillsAsync(employeeIds, ct);
        var rows = projects.Select(p =>
        {
            var people = members.TryGetValue(p.Id, out var map) ? map.Keys.ToList() : [];
            var reqs = needed.TryGetValue(p.Id, out var list) ? list : [];
            var coverage = reqs.Select(r =>
            {
                var matched = people.Count(id => skillMap.TryGetValue(id, out var ss)
                    && ss.Any(s => s.SkillId == r.SkillId && s.Level >= r.MinLevel));
                return new StaffingRequirement(r.SkillId, r.SkillName, r.MinLevel,
                    r.Headcount, matched, Math.Max(0, r.Headcount - matched));
            }).ToList();
            var required = reqs.Sum(r => r.Headcount);
            return new StaffingProject(p.Id, p.Code, p.Name, p.Status, required,
                people.Count, Math.Max(0, required - people.Count), coverage);
        }).OrderByDescending(p => p.Missing)
            .ThenBy(p => p.ProjectCode, StringComparer.Ordinal).ToList();
        return new(DateTimeOffset.UtcNow, new(from, to), rows);
    }
}
