using Hrms.Modules.Organization.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Lookups;

public sealed class SkillCatalogLookup(OrgDbContext db) : ISkillCatalogLookup
{
    public async Task<IReadOnlyList<SkillCatalogItem>> GetAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
        => await db.Skills.AsNoTracking().Where(s => ids.Contains(s.Id))
            .Select(s => new SkillCatalogItem(s.Id, s.Name)).ToListAsync(ct);
}
