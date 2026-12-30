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

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>>
        GetRequirementsAsync(IReadOnlyCollection<Guid> projectIds,
            CancellationToken ct = default)
    {
        var result = new Dictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>();
        if (projectIds.Count == 0)
            return result;

        // EF can List<Guid> de dich Contains thanh IN (...).
        var ids = projectIds.Distinct().ToList();

        // Du an khong co yeu cau van phai co key voi danh sach rong.
        foreach (var id in ids)
            result[id] = [];

        var rows = await db.Requirements
            .AsNoTracking()
            .Where(r => ids.Contains(r.ProjectId))
            .OrderByDescending(r => r.Weight)
            .ThenBy(r => r.SkillName)
            .Select(r => new
            {
                r.ProjectId,
                Snapshot = new ProjectRequirementSnapshot(
                    r.SkillId, r.SkillName, r.MinLevel, r.Weight, r.Headcount)
            })
            .ToListAsync(ct);

        foreach (var group in rows.GroupBy(r => r.ProjectId))
            result[group.Key] = group.Select(r => r.Snapshot).ToList();

        return result;
    }
}