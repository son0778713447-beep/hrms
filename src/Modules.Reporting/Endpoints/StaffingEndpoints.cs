using System.Security.Claims;
using Hrms.Modules.Reporting.Dashboard;
using Hrms.Modules.Reporting.Staffing;
using Hrms.Shared.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hrms.Modules.Reporting.Endpoints;

public static class StaffingEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reporting/bench", async (DateOnly? from, DateOnly? to,
            decimal? maxPercent, Guid? departmentId, StaffingService service,
            HttpContext http, IProjectLookup projects, IAssignmentVisibilityLookup visibility, CancellationToken ct) =>
        {
            var (start, end) = Resolve(from, to);
            var rangeError = DashboardEndpoints.CheckRange(start, end);
            if (rangeError is not null) return rangeError;
            var threshold = maxPercent ?? 30m;
            if (threshold is < 0 or > 100)
                return Results.Problem(title: "INVALID_MAX_PERCENT", statusCode: 400);
            IReadOnlyList<Guid>? allowed = null;
            if (!http.User.IsInRole("Admin"))
            {
                if (!Guid.TryParse(http.User.FindFirstValue("emp_id"), out var employeeId))
                    return Results.Problem(title: "EMPLOYEE_NOT_LINKED", statusCode: 403);
                var mine = await projects.GetByManagerAsync(employeeId, ct);
                allowed = await visibility.EmployeeIdsAsync(mine.Select(p => p.Id).ToList(), start, end, ct);
            }
            return Results.Ok(await service.BenchAsync(start, end, threshold, departmentId, ct, allowed));
        }).RequireAuthorization("ManagerOrAdmin");

        app.MapGet("/api/reporting/staffing", async (DateOnly? from, DateOnly? to,
            Guid? projectId, StaffingService service, IProjectLookup lookup,
            HttpContext http, CancellationToken ct) =>
        {
            var (start, end) = Resolve(from, to);
            var rangeError = DashboardEndpoints.CheckRange(start, end);
            if (rangeError is not null) return rangeError;
            var user = http.User;
            IReadOnlyList<ProjectSnapshot> projects;
            if (user.IsInRole("Admin"))
            {
                projects = await lookup.GetActiveAsync(ct);
            }
            else
            {
                if (!Guid.TryParse(user.FindFirstValue("emp_id"), out var managerId))
                    return Results.Problem(title: "EMPLOYEE_NOT_LINKED", statusCode: 403);
                projects = await lookup.GetByManagerAsync(managerId, ct);
            }
            projects = projects.Where(p => p.IsActive && p.Status == ProjectStatus.DangChay).ToList();
            if (projectId is { } id)
            {
                var project = await lookup.GetAsync(id, ct);
                if (project is null) return Results.Problem(title: "PROJECT_NOT_FOUND", statusCode: 404);
                if (!project.IsActive || project.Status != ProjectStatus.DangChay)
                    return Results.Problem(title: "PROJECT_CLOSED", statusCode: 409);
                if (!projects.Any(p => p.Id == id))
                    return Results.Problem(title: "OUT_OF_SCOPE", statusCode: 403);
                projects = projects.Where(p => p.Id == id).ToList();
            }
            return Results.Ok(await service.StaffingAsync(projects, start, end, ct));
        }).RequireAuthorization("ManagerOrAdmin");
    }

    private static (DateOnly From, DateOnly To) Resolve(DateOnly? from, DateOnly? to)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var first = new DateOnly(today.Year, today.Month, 1);
        return (from ?? first, to ?? first.AddMonths(1).AddDays(-1));
    }
}
