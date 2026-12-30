using Hrms.Modules.Reporting.Dashboard;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;

namespace Hrms.Modules.Reporting.Endpoints;

public static class DashboardEndpoints
{
    private const int MaxRangeDays = 366;

    public static IResult? CheckRange(DateOnly start, DateOnly end)
    {
        if (start > end)
            return Results.Problem(title: "INVALID_RANGE",
                detail: "from phai nho hon hoac bang to.",
                statusCode: StatusCodes.Status400BadRequest);

        if (end.DayNumber - start.DayNumber + 1 > MaxRangeDays)
            return Results.Problem(title: "RANGE_TOO_LONG",
                detail: "Khoang hoi toi da 366 ngay.",
                statusCode: StatusCodes.Status400BadRequest);

        return null;
    }

    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard/summary", async (
                HttpContext http, DashboardService svc,
                DateOnly? from, DateOnly? to, CancellationToken ct) =>
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                var first = new DateOnly(today.Year, today.Month, 1);
                var start = from ?? first;
                var end = to ?? first.AddMonths(1).AddDays(-1);

                if (start > end)
                    return Results.Problem(title: "INVALID_RANGE",
                        detail: "from phai nho hon hoac bang to.",
                        statusCode: StatusCodes.Status400BadRequest);

                if (end.DayNumber - start.DayNumber + 1 > MaxRangeDays)
                    return Results.Problem(title: "RANGE_TOO_LONG",
                        detail: "Khoang hoi toi da 366 ngay.",
                        statusCode: StatusCodes.Status400BadRequest);

                var user = http.User;

                // Admin kiem TRUOC: tai khoan co ca hai role van khong bi gioi han,
                // va khong can emp_id.
                if (user.IsInRole("Admin"))
                    return Results.Ok(await svc.GetForAdminAsync(start, end, ct));

                if (!Guid.TryParse(user.FindFirstValue("emp_id"), out var empId))
                    return Results.Problem(title: "EMPLOYEE_NOT_LINKED",
                        detail: "Tai khoan chua noi voi ho so nhan vien, lien he Admin.",
                        statusCode: StatusCodes.Status403Forbidden);

                // project_manager_id la Guid NHAN VIEN, khong phai sub.
                if (user.IsInRole("ProjectManager"))
                    return Results.Ok(await svc.GetForManagerAsync(empId, start, end, ct));

                return Results.Ok(await svc.GetForEmployeeAsync(empId, start, end, ct));
            })
            .WithName("DashboardSummary")
            .WithSummary("So lieu tong hop cho dashboard")
            .RequireAuthorization("AnyRole");

        app.MapGet("/api/dashboard/utilization", async (
                HttpContext http, DashboardService svc,
                DateOnly? from, DateOnly? to, Guid? departmentId,
                CancellationToken ct) =>
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                var first = new DateOnly(today.Year, today.Month, 1);
                var start = from ?? first;
                var end = to ?? first.AddMonths(1).AddDays(-1);

                var rangeError = CheckRange(start, end);
                if (rangeError is not null)
                    return rangeError;

                var user = http.User;

                // Admin kiem TRUOC: tai khoan co ca hai role van khong bi gioi han,
                // va khong can emp_id.
                if (user.IsInRole("Admin"))
                    return Results.Ok(await svc.GetUtilizationForAdminAsync(
                        start, end, departmentId, ct));

                if (!Guid.TryParse(user.FindFirstValue("emp_id"), out var empId))
                    return Results.Problem(title: "EMPLOYEE_NOT_LINKED",
                        detail: "Tai khoan chua noi voi ho so nhan vien, lien he Admin.",
                        statusCode: StatusCodes.Status403Forbidden);

                // project_manager_id la Guid NHAN VIEN, khong phai sub.
                if (user.IsInRole("ProjectManager"))
                    return Results.Ok(await svc.GetUtilizationForManagerAsync(
                        empId, start, end, departmentId, ct));

                return Results.Ok(await svc.GetUtilizationForEmployeeAsync(
                    empId, start, end, departmentId, ct));
            })
            .WithName("UtilizationReport")
            .WithSummary("Bao cao su dung nguon luc")
            .RequireAuthorization("AnyRole");
    }
}
