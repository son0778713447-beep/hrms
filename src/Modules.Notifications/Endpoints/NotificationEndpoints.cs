using System.Security.Claims;
using Hrms.Modules.Notifications.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hrms.Modules.Notifications.Endpoints;

public static class NotificationEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/ntf")
            .WithTags("Notifications")
            .RequireAuthorization("AnyRole");

        g.MapGet("/notifications", async (
            HttpContext http,
            NotificationService svc,
            bool unreadOnly = false,
            int limit = 50,
            CancellationToken ct = default) =>
        {
            if (limit < 1 || limit > 100)
                return Results.Problem(
                    title: "INVALID_LIMIT",
                    detail: "Tham so limit phai nam trong khoang 1..100.",
                    statusCode: StatusCodes.Status400BadRequest);

            var (empId, error) = ReadEmployeeId(http);
            if (empId is null) return error!;

            var res = await svc.ListAsync(empId.Value, unreadOnly, limit, ct);
            return Results.Ok(new { items = res.Items, unreadCount = res.UnreadCount });
        })
        .WithName("ListNotifications")
        .WithSummary("Danh sach thong bao cua nhan vien dang dang nhap");

        g.MapGet("/unread-count", async (
            HttpContext http, NotificationService svc, CancellationToken ct) =>
        {
            var (empId, error) = ReadEmployeeId(http);
            if (empId is null) return error!;

            var count = await svc.UnreadCountAsync(empId.Value, ct);
            return Results.Ok(new { count });
        })
        .WithName("UnreadNotificationCount")
        .WithSummary("So thong bao chua doc");

        g.MapPost("/notifications/{id:guid}/read", async (
            Guid id, HttpContext http, NotificationService svc, CancellationToken ct) =>
        {
            var (empId, error) = ReadEmployeeId(http);
            if (empId is null) return error!;

            var res = await svc.MarkReadAsync(empId.Value, id, ct);
            if (res is null)
                return Results.Problem(
                    title: "NOTIFICATION_NOT_FOUND",
                    detail: "Khong tim thay thong bao.",
                    statusCode: StatusCodes.Status404NotFound);

            return Results.Ok(new { id = res.Id, isRead = res.IsRead, readAt = res.ReadAt });
        })
        .WithName("MarkNotificationRead")
        .WithSummary("Danh dau mot thong bao da doc");

        g.MapPost("/notifications/read-all", async (
            HttpContext http, NotificationService svc, CancellationToken ct) =>
        {
            var (empId, error) = ReadEmployeeId(http);
            if (empId is null) return error!;

            var updated = await svc.MarkAllReadAsync(empId.Value, ct);
            return Results.Ok(new { updated });
        })
        .WithName("MarkAllNotificationsRead")
        .WithSummary("Danh dau tat ca thong bao cua minh da doc");
    }

    private static (Guid? EmpId, IResult? Error) ReadEmployeeId(HttpContext http)
    {
        if (Guid.TryParse(http.User.FindFirstValue("emp_id"), out var empId))
            return (empId, null);

        return (null, Results.Problem(
            title: "EMPLOYEE_NOT_LINKED",
            detail: "Tai khoan chua noi voi ho so nhan vien, lien he Admin.",
            statusCode: StatusCodes.Status403Forbidden));
    }
}