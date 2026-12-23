using Hrms.Modules.Projects.Data;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Hrms.Shared.Authorization;
using System.Security.Claims;

namespace Hrms.Modules.Projects.Endpoints;

public static class ProjEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        // Ca nhom doi dang nhap. Route nao can mo cong khai thi phai goi AllowAnonymous.
        var g = app.MapGroup("/api/proj").WithTags("Projects")
            .RequireAuthorization("AnyRole");

        g.MapGet("/projects", async (bool? includeInactive, ProjDbContext db, ClaimsPrincipal user,
            WorkforceAccess access, CancellationToken ct) =>
        {
            var self = WorkforceAccess.EmployeeId(user);
            if (!user.IsInRole("Admin") && self is null)
                return Results.Problem(title: "EMPLOYEE_NOT_LINKED", statusCode: 403);
            var assigned = self is { } employeeId
                ? await access.AssignedProjectIdsAsync(employeeId, ct) : [];
            var admin = user.IsInRole("Admin");
            var pm = user.IsInRole("ProjectManager");
            return Results.Ok(await db.Projects
                    .AsNoTracking()
                    .Where(p => p.IsActive || (includeInactive == true && (admin || pm)))
                    .Where(p => admin || (pm ? p.ProjectManagerId == self : assigned.Contains(p.Id)))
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
                    .ToListAsync(ct));
        })
            .WithName("ListProjects")
            .WithSummary("Danh sach du an");

        g.MapGet("/projects/{id:guid}", async (
                Guid id, IProjectLookup lookup, ClaimsPrincipal user, WorkforceAccess access, CancellationToken ct) =>
            {
                var p = await lookup.GetAsync(id, ct);
                if (p is null) return Results.NotFound();
                if (!await access.CanReadProjectAsync(user, p, ct)) return Results.StatusCode(403);
                return Results.Ok(p);
            })
            .WithName("GetProject")
            .WithSummary("Mot du an theo id");

        g.MapGet("/projects/{id:guid}/requirements", async (
                Guid id, IProjectRequirementLookup lookup, IProjectLookup projects,
                ClaimsPrincipal user, WorkforceAccess access, CancellationToken ct) =>
        {
            var project = await projects.GetAsync(id, ct);
            if (project is null) return Results.NotFound();
            if (!await access.CanReadProjectAsync(user, project, ct)) return Results.StatusCode(403);
            return Results.Ok(await lookup.GetRequirementsAsync(id, ct));
        })
            .WithName("GetProjectRequirements")
            .WithSummary("Ky nang du an can, kem cap toi thieu va trong so");
    }
}
