using System.Security.Claims;
using Hrms.Shared.Contracts;

namespace Hrms.Shared.Authorization;

/// <summary>Composes module-owned reads; null set means unrestricted Admin access.</summary>
public sealed class WorkforceAccess(IProjectLookup projects, IAssignmentVisibilityLookup assignments)
{
    public static Guid? EmployeeId(ClaimsPrincipal user)
        => Guid.TryParse(user.FindFirstValue("emp_id"), out var id) ? id : null;

    public async Task<IReadOnlyList<Guid>?> EmployeeIdsAsync(ClaimsPrincipal user,
        CancellationToken ct = default)
    {
        if (user.IsInRole("Admin")) return null;
        if (EmployeeId(user) is not { } self) return [];
        if (!user.IsInRole("ProjectManager")) return [self];
        var mine = await projects.GetByManagerAsync(self, ct);
        var members = await assignments.EmployeeIdsAsync(mine.Select(p => p.Id).ToList(),
            DateOnly.FromDateTime(DateTime.UtcNow), ct: ct);
        return members.Append(self).Distinct().ToList();
    }

    public async Task<bool> CanReadEmployeeAsync(ClaimsPrincipal user, Guid id, CancellationToken ct = default)
    {
        var ids = await EmployeeIdsAsync(user, ct);
        return ids is null || ids.Contains(id);
    }

    public async Task<bool> CanReadProjectAsync(ClaimsPrincipal user, ProjectSnapshot project,
        CancellationToken ct = default)
    {
        if (user.IsInRole("Admin")) return true;
        if (EmployeeId(user) is not { } self) return false;
        if (user.IsInRole("ProjectManager")) return project.ProjectManagerId == self;
        return (await assignments.ProjectIdsAsync(self, DateOnly.FromDateTime(DateTime.UtcNow), ct))
            .Contains(project.Id);
    }

    public Task<IReadOnlyList<Guid>> AssignedProjectIdsAsync(Guid employeeId, CancellationToken ct = default)
        => assignments.ProjectIdsAsync(employeeId, DateOnly.FromDateTime(DateTime.UtcNow), ct);
}
