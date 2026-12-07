using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Services;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Hrms.Modules.Allocation.Endpoints;

public static class AllocEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/alloc").WithTags("Allocation");

        g.MapGet("/assignments", async (
                Guid? employeeId, AllocDbContext db, CancellationToken ct) =>
        {
            var q = db.Assignments.AsNoTracking().Where(a => a.IsActive);

            if (employeeId is { } id)
                q = q.Where(a => a.EmployeeId == id);

            return Results.Ok(await q
                .OrderBy(a => a.FromDate)
                .Select(a => new
                {
                    a.Id,
                    a.EmployeeId,
                    a.ProjectId,
                    a.AllocationPct,
                    a.FromDate,
                    a.ToDate,
                    a.OverrideNote,
                    a.OverrideBy,
                    a.OverrideAt
                })
                .ToListAsync(ct));
        })
            .WithName("ListAssignments")
            .WithSummary("Danh sach phan cong dang hieu luc")
            .RequireAuthorization("AnyRole");

        g.MapGet("/workload", async (
                string ids, DateOnly from, DateOnly to,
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

            return Results.Ok(await lookup.GetWorkloadAsync(parsed, from, to, ct));
        })
            .WithName("GetWorkload")
            .WithSummary("Tai cua nhieu nhan vien trong mot khoang")
            .RequireAuthorization("ManagerOrAdmin");

        g.MapGet("/projects/{projectId:guid}/workload", async (
                Guid projectId, DateOnly from, DateOnly to,
                IAllocationLookup lookup, CancellationToken ct) =>
        {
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
                HttpContext http,
                AssignmentService svc, CancellationToken ct) =>
        {
            // JwtBearer da doi "sub" thanh ClaimTypes.NameIdentifier.
            var raw = http.User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? http.User.FindFirstValue("sub");

            if (!Guid.TryParse(raw, out var actorId))
                return Results.Problem(title: "ACTOR_UNKNOWN",
                    detail: "Token khong co ma nguoi dung.",
                    statusCode: StatusCodes.Status401Unauthorized);

            var result = await svc.CreateAsync(req, actorId, ct);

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
    }
}
