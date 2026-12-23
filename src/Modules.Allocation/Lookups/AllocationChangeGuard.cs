using Hrms.Modules.Allocation.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Allocation.Lookups;

public sealed class AllocationChangeGuard(AllocDbContext db) : IAllocationChangeGuard
{
    public Task<bool> HasLiveEmployeeAssignmentsAsync(Guid employeeId, DateOnly today, CancellationToken ct = default)
        => db.Assignments.AsNoTracking().AnyAsync(a => a.EmployeeId == employeeId && a.IsActive && a.ToDate >= today, ct);

    public Task<bool> ConflictsWithProjectAsync(Guid projectId, DateOnly today, DateOnly start, DateOnly end,
        bool acceptingAssignments, CancellationToken ct = default)
        => db.Assignments.AsNoTracking().AnyAsync(a => a.ProjectId == projectId && a.IsActive && a.ToDate >= today
            && (!acceptingAssignments || a.FromDate < start || a.ToDate > end), ct);
}
