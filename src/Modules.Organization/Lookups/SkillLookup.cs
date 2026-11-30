using Hrms.Modules.Organization.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Lookups;

public sealed class SkillLookup(OrgDbContext db) : IEmployeeSkillLookup
{
    public async Task<IReadOnlyList<EmployeeSkillSnapshot>> GetSkillsAsync(
        Guid employeeId, CancellationToken ct = default)
        => await db.EmployeeSkills
            .AsNoTracking()
            .Where(s => s.EmployeeId == employeeId && s.IsApproved)
            .OrderByDescending(s => s.Level)
            .ThenByDescending(s => s.Years)
            .Select(s => new EmployeeSkillSnapshot(
                s.SkillId,
                s.Skill.Name,
                s.Level,
                s.Years))
            .ToListAsync(ct);
}
