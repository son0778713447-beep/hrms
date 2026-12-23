using Hrms.Modules.Allocation.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Allocation.Lookups;

public sealed class AssignmentVisibilityLookup(AllocDbContext db) : IAssignmentVisibilityLookup
{
    public async Task<IReadOnlyList<Guid>> EmployeeIdsAsync(IReadOnlyCollection<Guid> projectIds,
        DateOnly from, DateOnly? to = null, CancellationToken ct = default)
        => await db.Assignments.AsNoTracking().Where(a => a.IsActive && projectIds.Contains(a.ProjectId)
            && a.ToDate >= from && (to == null || a.FromDate <= to))
            .Select(a => a.EmployeeId).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> ProjectIdsAsync(Guid employeeId, DateOnly from,
        CancellationToken ct = default)
        => await db.Assignments.AsNoTracking().Where(a => a.IsActive && a.EmployeeId == employeeId
            && a.ToDate >= from).Select(a => a.ProjectId).Distinct().ToListAsync(ct);
}
