using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Services;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Hrms.Modules.Allocation.Domain;

namespace Hrms.Modules.Allocation.Endpoints;

public static class AllocEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/alloc").WithTags("Allocation");

        g.MapGet("/assignments/{id:guid}/history", async (
            Guid id, HttpContext http, IProjectLookup projects, AllocDbContext db, CancellationToken ct) =>
        {
            var (scope, error) = await ReadScopeAsync(http, projects, ct);
            if (scope is null) return error!;
            if (!scope.IsAdmin && !scope.IsProjectManager)
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            var projectId = await db.Assignments.AsNoTracking().Where(a => a.Id == id)
                .Select(a => (Guid?)a.ProjectId).SingleOrDefaultAsync(ct);
            if (projectId is null) return Results.NotFound();
            if (!scope.IsAdmin && !scope.ProjectIds.Contains(projectId.Value))
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            return Results.Ok(await db.AssignmentAudits.AsNoTracking()
                .Where(a => a.AssignmentId == id).OrderBy(a => a.OccurredAt).ThenBy(a => a.Id).ToListAsync(ct));
        })
            .WithName("AssignmentHistory")
            .RequireAuthorization("ManagerOrAdmin");

        g.MapGet("/assignments", async (
                Guid? employeeId, HttpContext http, IProjectLookup projects,
                AllocDbContext db, CancellationToken ct) =>
        {
            var (scope, error) = await ReadScopeAsync(http, projects, ct);
            if (scope is null) return error!;

            var q = db.Assignments.AsNoTracking().Where(a => a.IsActive);

            if (scope.IsProjectManager)
            {
                var projectIds = scope.ProjectIds.ToList();   // EF can List<Guid>
                q = q.Where(a => projectIds.Contains(a.ProjectId));
            }
            else if (!scope.IsAdmin)   // Employee
            {
                if (employeeId is { } asked && asked != scope.EmployeeId)
                    return Results.Problem(title: "OUT_OF_SCOPE",
                        detail: "Ban chi duoc xem phan cong cua chinh minh.",
                        statusCode: StatusCodes.Status403Forbidden);

                var me = scope.EmployeeId;
                q = q.Where(a => a.EmployeeId == me);
            }

            if (employeeId is { } id)
                q = q.Where(a => a.EmployeeId == id);

            var rows = await q
                .OrderBy(a => a.FromDate)
                .Select(a => new AssignmentListItem(
                    a.Id, a.ProjectId, a.EmployeeId, a.AllocationPct,
                    a.FromDate, a.ToDate,
                    a.OverrideNote, a.OverrideBy, a.OverrideAt))
                .ToListAsync(ct);

            // Ghi chu override la noi bo cua quan ly: Employee khong duoc thay.
            if (!scope.IsAdmin && !scope.IsProjectManager)
                rows = rows
                    .Select(r => r with
                    {
                        OverrideNote = null,
                        OverrideBy = null,
                        OverrideAt = null
                    })
                    .ToList();

            return Results.Ok(rows);
        })
            .WithName("ListAssignments")
            .WithSummary("Danh sach phan cong dang hieu luc, theo pham vi")
            .RequireAuthorization("AnyRole");

        g.MapGet("/workload", async (
            string ids, DateOnly from, DateOnly to,
            HttpContext http, IProjectLookup projects, AllocDbContext db,
            IAllocationLookup lookup, CancellationToken ct) =>
        {
            var parsed = new List<Guid>();
            foreach (var s in ids.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Guid.TryParse(s, out var g))
                    return Results.Problem(title: "INVALID_IDS",
                        detail: "Tham so ids phai la danh sach Guid.",
                        statusCode: StatusCodes.Status400BadRequest);
                parsed.Add(g);
            }

            if (to.DayNumber - from.DayNumber + 1 > 366)
                return Results.Problem(title: "RANGE_TOO_LONG",
                    detail: "Khoang hoi toi da 366 ngay.",
                    statusCode: StatusCodes.Status400BadRequest);

            var (scope, error) = await ReadScopeAsync(http, projects, ct);
            if (scope is null) return error!;

            if (scope.IsProjectManager)
            {
                var projectIds = scope.ProjectIds.ToList();
                var allowed = await db.Assignments.AsNoTracking()
                    .Where(a => a.IsActive && projectIds.Contains(a.ProjectId))
                    .Select(a => a.EmployeeId)
                    .Distinct()
                    .ToListAsync(ct);

                var outside = ScopeRules.OutsideScope(parsed, allowed);
                if (outside.Count > 0)
                    return Results.Problem(title: "OUT_OF_SCOPE",
                        detail: "Khong co quyen xem tai cua: "
                                + string.Join(", ", outside.Take(3)),
                        statusCode: StatusCodes.Status403Forbidden);
            }

            return Results.Ok(await lookup.GetWorkloadAsync(parsed, from, to, ct));
        })
            .WithName("GetWorkload")
            .WithSummary("Tai cua nhieu nhan vien trong mot khoang")
            .RequireAuthorization("ManagerOrAdmin");

        g.MapGet("/projects/{projectId:guid}/workload", async (
            Guid projectId, DateOnly from, DateOnly to,
            HttpContext http, IProjectLookup projects,
            IAllocationLookup lookup, CancellationToken ct) =>
        {
            var (scope, error) = await ReadScopeAsync(http, projects, ct);
            if (scope is null) return error!;

            if (scope.IsProjectManager && !scope.ProjectIds.Contains(projectId))
                return Results.Problem(title: "OUT_OF_SCOPE",
                    detail: "Ban khong quan ly du an nay.",
                    statusCode: StatusCodes.Status403Forbidden);

            if (to.DayNumber - from.DayNumber + 1 > 366)
                return Results.Problem(title: "RANGE_TOO_LONG",
                    detail: "Khoang hoi toi da 366 ngay.",
                    statusCode: StatusCodes.Status400BadRequest);

            return Results.Ok(await lookup.GetProjectWorkloadAsync(
                projectId, from, to, ct));
        })
            .WithName("GetProjectWorkload")
            .WithSummary("Tai cua toan bo nhan vien thuoc mot du an")
            .RequireAuthorization("ManagerOrAdmin");

        g.MapPost("/assignments", async (
            CreateAssignmentRequest req,
            HttpContext http, IProjectLookup projects,
            AssignmentService svc, CancellationToken ct) =>
        {
            var (scope, error) = await ReadScopeAsync(http, projects, ct);
            if (scope is null) return error!;

            if (scope.IsProjectManager && !scope.ProjectIds.Contains(req.ProjectId))
                return Results.Problem(title: "OUT_OF_SCOPE",
                    detail: "Ban khong quan ly du an nay.",
                    statusCode: StatusCodes.Status403Forbidden);

            // override_by luon la sub (ma tai khoan), khong phai emp_id.
            var result = await svc.CreateAsync(req, scope.ActorId, ct);

            if (result.Error is { } err)
            {
                var status = err.Code.StartsWith("ASSIGN_PERCENT", StringComparison.Ordinal)
                             || err.Code.StartsWith("ASSIGN_INVALID", StringComparison.Ordinal)
                    ? StatusCodes.Status400BadRequest
                    : StatusCodes.Status409Conflict;

                return Results.Problem(
                    title: err.Code, detail: err.Message, statusCode: status);
            }

            return Results.Created(
                "/api/alloc/assignments",
                new { id = result.Id, warning = result.Warning });
        })
            .WithName("CreateAssignment")
            .WithSummary("Tao phan cong moi, kiem du 10 quy tac")
            .RequireAuthorization("ManagerOrAdmin");

        g.MapPost("/assignments/{id:guid}/cancel", async (
            Guid id, HttpContext http, IProjectLookup projects,
            AllocDbContext db, AssignmentService svc, CancellationToken ct) =>
        {
            var (scope, error) = await ReadScopeAsync(http, projects, ct);
            if (scope is null) return error!;

            var projectId = await db.Assignments.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => (Guid?)x.ProjectId)
                .FirstOrDefaultAsync(ct);
            if (projectId is null)
                return Results.Problem(title: "ASSIGNMENT_NOT_FOUND",
                    detail: "Khong tim thay phan cong.",
                    statusCode: StatusCodes.Status404NotFound);

            if (scope.IsProjectManager && !scope.ProjectIds.Contains(projectId.Value))
                return Results.Problem(title: "OUT_OF_SCOPE",
                    detail: "Ban khong quan ly du an cua phan cong nay.",
                    statusCode: StatusCodes.Status403Forbidden);

            var (cancelledId, cancelledAt, err) = await svc.CancelAsync(id, scope.ActorId, ct);
            if (err is not null)
                return Results.Problem(title: err.Code, detail: err.Message,
                    statusCode: err.Code == "ASSIGNMENT_NOT_FOUND"
                        ? StatusCodes.Status404NotFound
                        : StatusCodes.Status409Conflict);

            return Results.Ok(new { id = cancelledId, cancelledAt });
        })
            .WithName("CancelAssignment")
            .WithSummary("Huy mem mot phan cong (IsActive = false)")
            .RequireAuthorization("ManagerOrAdmin");

        g.MapPut("/assignments/{id:guid}", async (
        Guid id, UpdateAssignmentRequest req, HttpContext http,
        IProjectLookup projects, AllocDbContext db, AssignmentService svc,
        CancellationToken ct) =>
        {
            var (scope, error) = await ReadScopeAsync(http, projects, ct);
            if (scope is null) return error!;

            // Tim theo id truoc: khong ton tai la 404, roi moi kiem pham vi cua PM.
            var projectId = await db.Assignments.AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => (Guid?)a.ProjectId)
                .FirstOrDefaultAsync(ct);
            if (projectId is null)
                return Results.Problem(title: "ASSIGNMENT_NOT_FOUND",
                    detail: "Khong tim thay phan cong.",
                    statusCode: StatusCodes.Status404NotFound);

            if (scope.IsProjectManager && !scope.ProjectIds.Contains(projectId.Value))
                return Results.Problem(title: "OUT_OF_SCOPE",
                    detail: "Ban khong quan ly du an nay.",
                    statusCode: StatusCodes.Status403Forbidden);

            // override_by luon la sub (ma tai khoan), khong phai emp_id.
            var result = await svc.UpdateAsync(id, req, scope.ActorId, ct);

            if (result.Error is { } err)
            {
                var status = err.Code == "ASSIGNMENT_NOT_FOUND"
                    ? StatusCodes.Status404NotFound
                    : err.Code.StartsWith("ASSIGN_PERCENT", StringComparison.Ordinal)
                      || err.Code.StartsWith("ASSIGN_INVALID", StringComparison.Ordinal)
                        ? StatusCodes.Status400BadRequest
                        : StatusCodes.Status409Conflict;

                return Results.Problem(
                    title: err.Code, detail: err.Message, statusCode: status);
            }

            return Results.Ok(new { id = result.Id, warning = result.Warning });
        })
            .WithName("UpdateAssignment")
            .WithSummary("Sua ty le va ngay cua phan cong; khong doi du an hoac nhan vien")
            .RequireAuthorization("ManagerOrAdmin");
    }

    private sealed record AllocScope(
        bool IsAdmin, bool IsProjectManager,
        Guid ActorId,                       // claim sub: dung cho override_by
        Guid? EmployeeId,                   // claim emp_id: dung de tra pham vi
        IReadOnlyCollection<Guid> ProjectIds);

    private static async Task<(AllocScope? Scope, IResult? Error)> ReadScopeAsync(
        HttpContext http, IProjectLookup projects, CancellationToken ct)
    {
        var user = http.User;

        // JwtBearer da doi "sub" thanh ClaimTypes.NameIdentifier.
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? user.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var actorId))
            return (null, Results.Problem(title: "ACTOR_UNKNOWN",
                detail: "Token khong co ma nguoi dung.",
                statusCode: StatusCodes.Status401Unauthorized));

        // Admin kiem TRUOC: tai khoan co ca hai role van khong bi gioi han,
        // va khong can emp_id.
        if (user.IsInRole("Admin"))
            return (new AllocScope(true, false, actorId, null, []), null);

        // PM va Employee deu phai noi voi ho so nhan vien.
        if (!Guid.TryParse(user.FindFirstValue("emp_id"), out var empId))
            return (null, Results.Problem(title: "EMPLOYEE_NOT_LINKED",
                detail: "Tai khoan chua noi voi ho so nhan vien, lien he Admin.",
                statusCode: StatusCodes.Status403Forbidden));

        if (user.IsInRole("ProjectManager"))
        {
            var mine = await projects.GetByManagerAsync(empId, ct);   // Guid NHAN VIEN
            return (new AllocScope(false, true, actorId, empId,
                mine.Select(p => p.Id).ToList()), null);
        }

        // Employee
        return (new AllocScope(false, false, actorId, empId, []), null);
    }
}
public sealed record AssignmentListItem(
    Guid Id, Guid ProjectId, Guid EmployeeId, decimal AllocationPct,
    DateOnly FromDate, DateOnly ToDate,
    string? OverrideNote, Guid? OverrideBy, DateTimeOffset? OverrideAt);
