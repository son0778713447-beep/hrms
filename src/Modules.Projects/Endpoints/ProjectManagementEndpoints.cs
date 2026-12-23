using System.Security.Claims;
using Hrms.Modules.Projects.Data;
using Hrms.Shared.Authorization;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Hrms.Modules.Projects.Endpoints;

public sealed record ProjectWriteRequest(string Code, string Name, ProjectStatus Status,
    DateOnly StartDate, DateOnly EndDate, Guid ProjectManagerId, string? RequiredPositionName, bool IsActive);
public sealed record RequirementWriteRequest(Guid SkillId, int MinLevel, decimal Weight, int Headcount);
public sealed record ProjectRequirementsRequest(IReadOnlyList<RequirementWriteRequest> Requirements);

public static class ProjectManagementEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/proj/projects").RequireAuthorization("ManagerOrAdmin");
        group.MapPost("", (ProjectWriteRequest request, ClaimsPrincipal user, ProjDbContext db,
            IEmployeeLookup employees, IProjectManagerEligibilityLookup managers, IAllocationChangeGuard guard, CancellationToken ct)
            => SaveAsync(null, request, user, db, employees, managers, guard, ct));
        group.MapPut("/{id:guid}", (Guid id, ProjectWriteRequest request, ClaimsPrincipal user, ProjDbContext db,
            IEmployeeLookup employees, IProjectManagerEligibilityLookup managers, IAllocationChangeGuard guard, CancellationToken ct)
            => SaveAsync(id, request, user, db, employees, managers, guard, ct));
        group.MapGet("/{id:guid}/history", async (Guid id, ClaimsPrincipal user, ProjDbContext db, CancellationToken ct) =>
        {
            var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
            if (project is null) return Results.NotFound();
            if (!CanManage(user, project.ProjectManagerId)) return Results.StatusCode(403);
            return Results.Ok(await db.ProjectAudits.AsNoTracking().Where(a => a.ProjectId == id)
                .OrderBy(a => a.OccurredAt).ThenBy(a => a.Id).ToListAsync(ct));
        });
        group.MapPut("/{id:guid}/requirements", SaveRequirementsAsync);
    }

    private static bool CanManage(ClaimsPrincipal user, Guid manager)
        => user.IsInRole("Admin") || (user.IsInRole("ProjectManager") && WorkforceAccess.EmployeeId(user) == manager);

    private static async Task<IResult> SaveAsync(Guid? id, ProjectWriteRequest request, ClaimsPrincipal user,
        ProjDbContext db, IEmployeeLookup employees, IProjectManagerEligibilityLookup managers,
        IAllocationChangeGuard guard, CancellationToken ct)
    {
        if (!CanManage(user, request.ProjectManagerId)) return Results.StatusCode(403);
        var code = request.Code?.Trim();
        var name = request.Name?.Trim();
        var position = string.IsNullOrWhiteSpace(request.RequiredPositionName) ? null : request.RequiredPositionName.Trim();
        if (string.IsNullOrEmpty(code) || code.Length > 20 || string.IsNullOrEmpty(name) || name.Length > 200
            || !Enum.IsDefined(request.Status) || request.StartDate >= request.EndDate || request.StartDate == default
            || position?.Length > 120)
            return Results.Problem(title: "INVALID_PROJECT", statusCode: 400);
        await using var transaction = await BeginWriteAsync(db, id ?? Guid.NewGuid(), ct);
        var project = id is null ? new Project { Id = Guid.NewGuid() }
            : await db.Projects.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (project is null) return Results.NotFound();
        if (id is not null && !CanManage(user, project.ProjectManagerId)) return Results.StatusCode(403);
        var manager = await employees.GetAsync(request.ProjectManagerId, ct);
        if (manager is null || !manager.IsActive || !await managers.IsEligibleAsync(manager.Id, ct))
            return Results.Problem(title: "INVALID_PROJECT_MANAGER", statusCode: 400);
        if (await db.Projects.AnyAsync(p => p.Code == code && p.Id != project.Id, ct))
            return Results.Problem(title: "DUPLICATE_PROJECT_CODE", statusCode: 409);
        if (id is not null && await guard.ConflictsWithProjectAsync(project.Id, DateOnly.FromDateTime(DateTime.UtcNow),
            request.StartDate, request.EndDate, request.IsActive && request.Status == ProjectStatus.DangChay, ct))
            return Results.Problem(title: "LIVE_ASSIGNMENTS", detail: "Hãy xử lý phân công hiện tại/tương lai trước.", statusCode: 409);
        project.Code = code; project.Name = name; project.Status = request.Status;
        project.StartDate = request.StartDate; project.EndDate = request.EndDate;
        project.ProjectManagerId = request.ProjectManagerId; project.RequiredPositionName = position; project.IsActive = request.IsActive;
        if (id is null) db.Projects.Add(project);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Results.Problem(title: "DUPLICATE_PROJECT_CODE", statusCode: 409);
        }
        return id is null ? Results.Created($"/api/proj/projects/{project.Id}", new { project.Id }) : Results.Ok(new { project.Id });
    }

    private static async Task<IResult> SaveRequirementsAsync(Guid id, ProjectRequirementsRequest request,
        ClaimsPrincipal user, ProjDbContext db, ISkillCatalogLookup catalog, CancellationToken ct)
    {
        await using var transaction = await BeginWriteAsync(db, id, ct);
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (project is null) return Results.NotFound();
        if (!CanManage(user, project.ProjectManagerId)) return Results.StatusCode(403);
        var rows = request.Requirements;
        if (rows is null || rows.Count > 100 || rows.Any(r => r is null || r.MinLevel is < 1 or > 5 || r.Headcount < 1
            || r.Weight is < 1 or > 5 || decimal.Round(r.Weight, 2) != r.Weight)
            || rows.Select(r => r.SkillId).Distinct().Count() != rows.Count)
            return Results.Problem(title: "INVALID_REQUIREMENTS", statusCode: 400);
        var skills = await catalog.GetAsync(rows.Select(r => r.SkillId).ToList(), ct);
        if (skills.Count != rows.Count) return Results.Problem(title: "SKILL_NOT_FOUND", statusCode: 400);
        var existing = await db.Requirements.Where(r => r.ProjectId == id).ToListAsync(ct);
        foreach (var removed in existing.Where(r => !rows.Any(n => n.SkillId == r.SkillId))) db.Requirements.Remove(removed);
        foreach (var row in rows)
        {
            var entity = existing.SingleOrDefault(r => r.SkillId == row.SkillId);
            if (entity is null)
            {
                entity = new ProjectRequirement { Id = Guid.NewGuid(), ProjectId = id, SkillId = row.SkillId };
                db.Requirements.Add(entity);
            }
            entity.SkillName = skills.Single(s => s.Id == row.SkillId).Name;
            entity.MinLevel = row.MinLevel; entity.Weight = row.Weight; entity.Headcount = row.Headcount;
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.Ok(new { projectId = id });
    }

    private static async Task<IDbContextTransaction> BeginWriteAsync(ProjDbContext db, Guid id, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var resource = $"hrms:allocation:project:{id:D}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result=sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive',
                    @LockOwner='Transaction', @LockTimeout=15000;
                IF @result < 0 THROW 51000, 'Unable to acquire project management lock.', 1;
                """, ct);
            return transaction;
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
}
