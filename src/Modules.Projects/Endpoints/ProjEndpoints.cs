using Hrms.Modules.Projects.Data;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Projects.Endpoints;

public static class ProjEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        // Ca nhom doi dang nhap. Route nao can mo cong khai thi phai goi AllowAnonymous.
        var g = app.MapGroup("/api/proj").WithTags("Projects")
            .RequireAuthorization("AnyRole");

        g.MapGet("/projects", async (ProjDbContext db, CancellationToken ct) =>
                await db.Projects
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.Code)
                    .Select(p => new
                    {
                        p.Id,
                        p.Code,
                        p.Name,
                        p.Status,
                        p.StartDate,
                        p.EndDate,
                        p.ProjectManagerId,
                        p.RequiredPositionName,
                        p.IsActive,
                        RequirementCount = p.Requirements.Count
                    })
                    .ToListAsync(ct))
            .WithName("ListProjects")
            .WithSummary("Danh sach du an");

        g.MapGet("/projects/{id:guid}", async (
                Guid id, IProjectLookup lookup, CancellationToken ct) =>
            {
                var p = await lookup.GetAsync(id, ct);
                return p is null ? Results.NotFound() : Results.Ok(p);
            })
            .WithName("GetProject")
            .WithSummary("Mot du an theo id");

        g.MapGet("/projects/{id:guid}/requirements", async (
                Guid id, IProjectRequirementLookup lookup, CancellationToken ct) =>
                Results.Ok(await lookup.GetRequirementsAsync(id, ct)))
            .WithName("GetProjectRequirements")
            .WithSummary("Ky nang du an can, kem cap toi thieu va trong so");
    }
}