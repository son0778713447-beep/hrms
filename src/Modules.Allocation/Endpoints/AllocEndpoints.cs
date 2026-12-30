using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Services;
using Hrms.Shared.Contracts;
using Hrms.Shared.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Hrms.Modules.Allocation.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Hrms.Modules.Allocation.Endpoints;

public static class AllocEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/alloc").WithTags("Allocation");

        // Manual selection is intentionally independent of suggestion rank/limit/skill filters.
        g.MapGet("/projects/{projectId:guid}/candidates", async (
            Guid projectId, DateOnly from, DateOnly to, string? q, int? page, int? limit,
            HttpContext http, IProjectLookup projects, [FromServices] IEmployeeLookup employees,
            [FromServices] IEmployeeSkillLookup skills, [FromServices] IProjectRequirementLookup requirements,
            IAllocationLookup allocations, [FromServices] ILeaveLookup leaves, CancellationToken ct) =>
        {
            var (scope, error) = await ReadScopeAsync(http, projects, ct);
            if (scope is null) return error!;
            var project = await projects.GetAsync(projectId, ct);
            if (project is null) return Results.NotFound();
            if (!scope.IsAdmin && !scope.ProjectIds.Contains(projectId)) return Results.StatusCode(403);
            if (from > to || to.DayNumber - from.DayNumber + 1 > 366)
                return Results.Problem(title: "INVALID_RANGE", statusCode: 400);
            var size = limit ?? 20;
            var number = page ?? 1;
            if (number < 1 || number > 10000 || size < 1 || size > 50 || q?.Length > 100)
                return Results.Problem(title: "INVALID_SEARCH", statusCode: 400);
            var search = q?.Trim();
            var staff = (await employees.GetActiveAsync(ct))
                .Where(e => string.IsNullOrEmpty(search) || e.Code.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || e.FullName.Contains(search, StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.Code, StringComparer.Ordinal).Skip((number - 1) * size).Take(size).ToList();
            var ids = staff.Select(e => e.Id).ToList();
            var loads = await allocations.GetWorkloadAsync(ids, from, to, ct);
            var approved = await skills.GetSkillsAsync(ids, ct);
            var days = await leaves.GetApprovedLeaveDaysAsync(ids, from, to, ct);
            var needed = await requirements.GetRequirementsAsync(projectId, ct);
            return Results.Ok(staff.Select(e => new
            {
                e.Id, e.Code, e.FullName, e.DepartmentName, e.PositionName,
                TotalPercent = loads[e.Id].TotalPercent,
                AveragePercent = loads[e.Id].AveragePercent,
                MissingSkillIds = needed.Where(r => !approved[e.Id].Any(s =>
                    s.SkillId == r.SkillId && s.Level >= r.MinLevel)).Select(r => r.SkillId).ToList(),
                LeaveDays = days[e.Id],
            }));
        }).RequireAuthorization("ManagerOrAdmin").WithName("ManualAllocationCandidates");

        g.MapGet("/assignments/{id:guid}/history", async (
            Guid id, HttpContext http, IProjectLookup projects, AllocDbContext db, CancellationToken ct) =>
        {
            var projectId = await db.Assignments.AsNoTracking().Where(a => a.Id == id)
                .Select(a => (Guid?)a.ProjectId).SingleOrDefaultAsync(ct);
            if (projectId is null) return Results.NotFound();
            if (!http.User.IsInRole("Admin"))
            {
                var project = await projects.GetAsync(projectId.Value, ct);
                var employee = WorkforceAccess.EmployeeId(http.User);
                if (!http.User.IsInRole("ProjectManager") || employee is null || project?.ProjectManagerId != employee)
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
            }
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
                    .Where(a => a.IsActive && projectIds.Contains(a.ProjectId)
                        && a.FromDate <= to && a.ToDate >= from)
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

            var loads = await lookup.GetWorkloadAsync(parsed, from, to, ct);
            return Results.Ok(Redact(loads, scope));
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

            return Results.Ok(Redact(await lookup.GetProjectWorkloadAsync(
                projectId, from, to, ct), scope));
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
            var result = await svc.CreateAsync(req, scope.ActorId, ct, scope.IsAdmin ? null : scope.EmployeeId);

            if (result.Error is { } err)
            {
                if (err.Code == "OUT_OF_SCOPE") return Results.StatusCode(403);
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

            var (cancelledId, cancelledAt, err) = await svc.CancelAsync(id, scope.ActorId, ct, scope.IsAdmin ? null : scope.EmployeeId);
            if (err?.Code == "OUT_OF_SCOPE") return Results.StatusCode(403);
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
            var result = await svc.UpdateAsync(id, req, scope.ActorId, ct, scope.IsAdmin ? null : scope.EmployeeId);

            if (result.Error is { } err)
            {
                if (err.Code == "OUT_OF_SCOPE") return Results.StatusCode(403);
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

    private static IReadOnlyDictionary<Guid, WorkloadSnapshot> Redact(
        IReadOnlyDictionary<Guid, WorkloadSnapshot> loads, AllocScope scope)
        => scope.IsAdmin ? loads : loads.ToDictionary(kv => kv.Key, kv => kv.Value with
        {
            Assignments = kv.Value.Assignments.Where(a => scope.ProjectIds.Contains(a.ProjectId)).ToList()
        });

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
