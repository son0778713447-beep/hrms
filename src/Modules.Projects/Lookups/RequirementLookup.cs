using Hrms.Modules.Projects.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Projects.Lookups;

public sealed class RequirementLookup(ProjDbContext db) : IProjectRequirementLookup
{
    public async Task<IReadOnlyList<ProjectRequirementSnapshot>> GetRequirementsAsync(
        Guid projectId, CancellationToken ct = default)
        => await db.Requirements
            .AsNoTracking()
            .Where(r => r.ProjectId == projectId)
            .OrderByDescending(r => r.Weight)
            .ThenBy(r => r.SkillName)
            .Select(r => new ProjectRequirementSnapshot(
                r.SkillId,
                r.SkillName,
                r.MinLevel,
                r.Weight,
                r.Headcount))
            .ToListAsync(ct);
}