using Hrms.Modules.Identity.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Identity.Services;

public sealed class ProjectManagerEligibilityLookup(AuthDbContext db) : IProjectManagerEligibilityLookup
{
    public Task<bool> IsEligibleAsync(Guid employeeId, CancellationToken ct = default)
        => (from user in db.Users.AsNoTracking()
            join membership in db.UserRoles.AsNoTracking() on user.Id equals membership.UserId
            join role in db.Roles.AsNoTracking() on membership.RoleId equals role.Id
            where user.EmployeeId == employeeId && user.IsActive && role.Name == "ProjectManager"
                && (!user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow)
            select user.Id).AnyAsync(ct);
}
