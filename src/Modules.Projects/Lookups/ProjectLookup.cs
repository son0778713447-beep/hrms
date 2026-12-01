using Hrms.Modules.Projects.Data;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
 
namespace Hrms.Modules.Projects.Lookups;
 
public sealed class ProjectLookup(ProjDbContext db) : IProjectLookup
{
    public async Task<ProjectSnapshot?> GetAsync(
        Guid id, CancellationToken ct = default)
        => await db.Projects
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProjectSnapshot(
                p.Id,
                p.Code,
                p.Name,
                p.Status,
                p.StartDate,
                p.EndDate,
                p.ProjectManagerId,
                p.RequiredPositionName,
                p.IsActive))
            .FirstOrDefaultAsync(ct);
}
