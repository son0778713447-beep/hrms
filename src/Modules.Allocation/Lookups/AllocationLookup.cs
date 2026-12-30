using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Domain;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Allocation.Lookups;

public sealed class AllocationLookup(AllocDbContext db) : IAllocationLookup
{
    private const int MaxRangeDays = 366;

    private static readonly WorkloadSnapshot Empty =
        new(0m, WorkloadLevel.Normal, []);

    public async Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetWorkloadAsync(
        IReadOnlyCollection<Guid> employeeIds,
        DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var result = new Dictionary<Guid, WorkloadSnapshot>();

        if (employeeIds.Count == 0 || from > to)
            return result;

        if (to.DayNumber - from.DayNumber + 1 > MaxRangeDays)
            throw new ArgumentOutOfRangeException(
                nameof(to), "Khoang hoi toi da 366 ngay.");

        var ids = employeeIds.Distinct().ToList();

        // Moi id deu co key, ke ca nguoi khong co phan cong nao.
        foreach (var id in ids)
            result[id] = Empty;

        var rows = await db.Assignments
            .AsNoTracking()
            .Where(a => ids.Contains(a.EmployeeId)
                        && a.IsActive
                        && a.FromDate <= to
                        && a.ToDate >= from)
            .Select(a => new
            {
                a.Id,
                a.EmployeeId,
                a.ProjectId,
                a.AllocationPct,
                a.FromDate,
                a.ToDate
            })
            .ToListAsync(ct);

        foreach (var group in rows.GroupBy(r => r.EmployeeId))
        {
            var slices = group
                .Select(r => new AllocationSlice(
                    r.Id, r.EmployeeId, r.ProjectId,
                    r.AllocationPct, r.FromDate, r.ToDate, true))
                .ToList();

            var total = WorkloadCalculator.Total(slices, from, to);

            var briefs = slices
                .OrderBy(s => s.From)
                .Select(s => new AssignmentBrief(
                    s.Id, s.ProjectId, s.Percent, s.From, s.To))
                .ToList();

            result[group.Key] = new WorkloadSnapshot(
                total, LevelOf(total), briefs)
            {
                AveragePercent = WorkloadCalculator.Average(slices, from, to)
            };
        }

        return result;
    }

    public async Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetProjectWorkloadAsync(
        Guid projectId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (from > to)
            return new Dictionary<Guid, WorkloadSnapshot>();

        // Nguoi thuoc du an duoc suy ra tu chinh phan cong:
        // ai co phan cong hieu luc trong du an nay thi thuoc du an.
        var employeeIds = await db.Assignments
            .AsNoTracking()
            .Where(a => a.ProjectId == projectId && a.IsActive
                && a.FromDate <= to && a.ToDate >= from)
            .Select(a => a.EmployeeId)
            .Distinct()
            .ToListAsync(ct);

        if (employeeIds.Count == 0)
            return new Dictionary<Guid, WorkloadSnapshot>();

        return await GetWorkloadAsync(employeeIds, from, to, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<Guid, WorkloadSnapshot>>>
        GetWorkloadForProjectsAsync(
            IReadOnlyCollection<Guid> projectIds, DateOnly from, DateOnly to,
            CancellationToken ct = default)
    {
        var result = new Dictionary<Guid, IReadOnlyDictionary<Guid, WorkloadSnapshot>>();

        if (projectIds.Count == 0 || from > to)
            return result;

        if (to.DayNumber - from.DayNumber + 1 > MaxRangeDays)
            throw new ArgumentOutOfRangeException(nameof(to), "Khoang hoi toi da 366 ngay.");

        var ids = projectIds.Distinct().ToList();
        foreach (var id in ids)
            result[id] = new Dictionary<Guid, WorkloadSnapshot>();

        var rows = await db.Assignments
            .AsNoTracking()
            .Where(a => ids.Contains(a.ProjectId) && a.IsActive
                        && a.FromDate <= to && a.ToDate >= from)
            .Select(a => new { a.ProjectId, a.EmployeeId })
            .ToListAsync(ct);

        if (rows.Count == 0)
            return result;

        // Tai tra ve la tai TOAN BO cua nguoi do, khong phai phan trong du an.
        var employeeIds = rows.Select(r => r.EmployeeId).Distinct().ToList();
        var workloads = await GetWorkloadAsync(employeeIds, from, to, ct);

        foreach (var group in rows.GroupBy(r => r.ProjectId))
            result[group.Key] = group
                .Select(r => r.EmployeeId)
                .Distinct()
                .Where(workloads.ContainsKey)
                .ToDictionary(id => id, id => workloads[id]);

        return result;
    }

    /// <summary>Nguong theo hop dong: Normal duoi 90, Warning 90..100, Overload tren 100.</summary>
    private static WorkloadLevel LevelOf(decimal total)
        => total > 100m ? WorkloadLevel.Overload
         : total >= 90m ? WorkloadLevel.Warning
         : WorkloadLevel.Normal;
}
