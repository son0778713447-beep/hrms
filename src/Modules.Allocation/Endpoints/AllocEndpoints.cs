using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Services;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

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
                    a.ToDate
                })
                .ToListAsync(ct));
        })
            .WithName("ListAssignments")
            .WithSummary("Danh sach phan cong dang hieu luc");

        g.MapGet("/workload", async (
                string ids, DateOnly from, DateOnly to,
                IAllocationLookup lookup, CancellationToken ct) =>
        {
            var parsed = ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(Guid.Parse)
                            .ToList();
            return Results.Ok(await lookup.GetWorkloadAsync(parsed, from, to, ct));
        })
            .WithName("GetWorkload")
            .WithSummary("Tai cua nhieu nhan vien trong mot khoang");

        g.MapGet("/projects/{projectId:guid}/workload", async (
                Guid projectId, DateOnly from, DateOnly to,
                IAllocationLookup lookup, CancellationToken ct) =>
                Results.Ok(await lookup.GetProjectWorkloadAsync(
                    projectId, from, to, ct)))
            .WithName("GetProjectWorkload")
            .WithSummary("Tai cua toan bo nhan vien thuoc mot du an");

        g.MapPost("/assignments", async (
                CreateAssignmentRequest req,
                AssignmentService svc, CancellationToken ct) =>
        {
            var result = await svc.CreateAsync(req, ct);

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
                $"/api/alloc/assignments/{result.Id}",
                new { id = result.Id, warning = result.Warning });
        })
            .WithName("CreateAssignment")
            .WithSummary("Tao phan cong moi, kiem du 10 quy tac");
    }
}
