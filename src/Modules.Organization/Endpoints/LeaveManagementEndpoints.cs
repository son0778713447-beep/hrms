using System.Security.Claims;
using Hrms.Modules.Organization.Data;
using Hrms.Modules.Organization.Services;
using Hrms.Shared.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Endpoints;

public sealed record LeaveWriteRequest(Guid EmployeeId, DateOnly FromDate, DateOnly ToDate);

public sealed record LeaveItem(
    Guid Id, Guid EmployeeId, string EmployeeCode, string EmployeeName,
    string DepartmentName, DateOnly FromDate, DateOnly ToDate, string Status);

/// <summary>
/// Quan ly don nghi phep: xem, them, sua, xoa, duyet, tu choi.
/// Admin thay toan bo; PM chi thay nhan vien thuoc du an minh quan ly va chinh minh.
/// </summary>
public static class LeaveManagementEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/org/leave-requests")
            .WithTags("Organization - Leave")
            .RequireAuthorization("ManagerOrAdmin");

        g.MapGet(string.Empty, async (
            Guid? employeeId, string? status, DateOnly? from, DateOnly? to,
            OrgDbContext db, ClaimsPrincipal user, WorkforceAccess access,
            CancellationToken ct) =>
        {
            if (status is not null)
            {
                var statusError = LeaveRules.ValidateStatus(status);
                if (statusError is not null) return ToProblem(statusError);
            }

            if (from is { } rangeFrom && to is { } rangeTo && rangeFrom > rangeTo)
                return ToProblem(new LeaveError("LEAVE_INVALID_RANGE",
                    "Ngay bat dau phai truoc hoac bang ngay ket thuc.", 400));

            var visible = await access.EmployeeIdsAsync(user, ct);
            if (employeeId is { } filterId && visible is not null && !visible.Contains(filterId))
                return OutOfScope();

            var query = db.LeaveRequests.AsNoTracking();
            if (visible is not null) query = query.Where(l => visible.Contains(l.EmployeeId));
            if (employeeId is { } eid) query = query.Where(l => l.EmployeeId == eid);
            if (status is not null) query = query.Where(l => l.Status == status);
            if (from is { } f) query = query.Where(l => l.ToDate >= f);
            if (to is { } t) query = query.Where(l => l.FromDate <= t);

            var rows = await (
                from l in query
                join e in db.Employees.AsNoTracking() on l.EmployeeId equals e.Id
                join d in db.Departments.AsNoTracking() on e.DepartmentId equals d.Id
                orderby l.FromDate descending, e.Code
                select new LeaveItem(
                    l.Id, l.EmployeeId, e.Code, e.FullName, d.Name,
                    l.FromDate, l.ToDate, l.Status))
                .ToListAsync(ct);

            return Results.Ok(rows);
        })
        .WithName("ListLeaveRequests")
        .WithSummary("Danh sach don nghi phep trong pham vi");

        g.MapGet("/{id:guid}", async (
            Guid id, OrgDbContext db, ClaimsPrincipal user, WorkforceAccess access,
            CancellationToken ct) =>
        {
            var leave = await db.LeaveRequests.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, ct);
            if (leave is null) return ToProblem(NotFound());
            if (!await access.CanReadEmployeeAsync(user, leave.EmployeeId, ct)) return OutOfScope();

            var item = await LoadItemAsync(db, id, ct);
            return item is null ? ToProblem(NotFound()) : Results.Ok(item);
        })
        .WithName("GetLeaveRequest")
        .WithSummary("Mot don nghi phep theo id");

        g.MapPost(string.Empty, async (
            LeaveWriteRequest request, OrgDbContext db, ClaimsPrincipal user,
            WorkforceAccess access, CancellationToken ct) =>
        {
            var rangeError = LeaveRules.ValidateRange(request.FromDate, request.ToDate);
            if (rangeError is not null) return ToProblem(rangeError);

            if (!await db.Employees.AsNoTracking().AnyAsync(e => e.Id == request.EmployeeId, ct))
                return ToProblem(new LeaveError("EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.", 404));

            if (!await access.CanReadEmployeeAsync(user, request.EmployeeId, ct))
                return OutOfScope();

            var existing = await LoadSnapshotsAsync(db, ct);
            var overlapError = LeaveRules.CheckOverlap(
                null, request.EmployeeId, request.FromDate, request.ToDate, existing);
            if (overlapError is not null) return ToProblem(overlapError);

            var entity = new LeaveRequest
            {
                Id = Guid.NewGuid(),
                EmployeeId = request.EmployeeId,
                FromDate = request.FromDate,
                ToDate = request.ToDate,
                Status = LeaveRules.Pending,
            };
            db.LeaveRequests.Add(entity);
            await db.SaveChangesAsync(ct);

            var item = await LoadItemAsync(db, entity.Id, ct);
            return Results.Created($"/api/org/leave-requests/{entity.Id}", item);
        })
        .WithName("CreateLeaveRequest")
        .WithSummary("Tao don nghi phep");

        g.MapPut("/{id:guid}", async (
            Guid id, LeaveWriteRequest request, OrgDbContext db, ClaimsPrincipal user,
            WorkforceAccess access, CancellationToken ct) =>
        {
            var entity = await db.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, ct);
            if (entity is null) return ToProblem(NotFound());
            if (!await access.CanReadEmployeeAsync(user, entity.EmployeeId, ct)) return OutOfScope();

            var rangeError = LeaveRules.ValidateRange(request.FromDate, request.ToDate);
            if (rangeError is not null) return ToProblem(rangeError);

            if (!await db.Employees.AsNoTracking().AnyAsync(e => e.Id == request.EmployeeId, ct))
                return ToProblem(new LeaveError("EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.", 404));

            if (request.EmployeeId != entity.EmployeeId
                && !await access.CanReadEmployeeAsync(user, request.EmployeeId, ct))
                return OutOfScope();

            var existing = await LoadSnapshotsAsync(db, ct);
            var overlapError = LeaveRules.CheckOverlap(
                id, request.EmployeeId, request.FromDate, request.ToDate, existing);
            if (overlapError is not null) return ToProblem(overlapError);

            entity.EmployeeId = request.EmployeeId;
            entity.FromDate = request.FromDate;
            entity.ToDate = request.ToDate;
            await db.SaveChangesAsync(ct);

            return Results.Ok(await LoadItemAsync(db, id, ct));
        })
        .WithName("UpdateLeaveRequest")
        .WithSummary("Sua don nghi phep");

        g.MapDelete("/{id:guid}", async (
            Guid id, OrgDbContext db, ClaimsPrincipal user, WorkforceAccess access,
            CancellationToken ct) =>
        {
            var entity = await db.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, ct);
            if (entity is null) return ToProblem(NotFound());
            if (!await access.CanReadEmployeeAsync(user, entity.EmployeeId, ct)) return OutOfScope();

            db.LeaveRequests.Remove(entity);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        })
        .WithName("DeleteLeaveRequest")
        .WithSummary("Xoa don nghi phep");

        g.MapPost("/{id:guid}/approve", async (
            Guid id, OrgDbContext db, ClaimsPrincipal user, WorkforceAccess access,
            CancellationToken ct) => await DecideAsync(id, LeaveRules.Approved, db, user, access, ct))
        .WithName("ApproveLeaveRequest")
        .WithSummary("Duyet don nghi phep");

        g.MapPost("/{id:guid}/reject", async (
            Guid id, OrgDbContext db, ClaimsPrincipal user, WorkforceAccess access,
            CancellationToken ct) => await DecideAsync(id, LeaveRules.Rejected, db, user, access, ct))
        .WithName("RejectLeaveRequest")
        .WithSummary("Tu choi don nghi phep");
    }

    private static async Task<IResult> DecideAsync(
        Guid id, string newStatus, OrgDbContext db, ClaimsPrincipal user,
        WorkforceAccess access, CancellationToken ct)
    {
        var entity = await db.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (entity is null) return ToProblem(NotFound());
        if (!await access.CanReadEmployeeAsync(user, entity.EmployeeId, ct)) return OutOfScope();

        var decisionError = LeaveRules.CheckDecision(
            new LeaveSnapshot(entity.Id, entity.EmployeeId, entity.FromDate, entity.ToDate, entity.Status));
        if (decisionError is not null) return ToProblem(decisionError);

        entity.Status = newStatus;
        await db.SaveChangesAsync(ct);
        return Results.Ok(await LoadItemAsync(db, id, ct));
    }

    private static Task<List<LeaveSnapshot>> LoadSnapshotsAsync(OrgDbContext db, CancellationToken ct)
        => db.LeaveRequests.AsNoTracking()
            .Select(l => new LeaveSnapshot(l.Id, l.EmployeeId, l.FromDate, l.ToDate, l.Status))
            .ToListAsync(ct);

    private static Task<LeaveItem?> LoadItemAsync(OrgDbContext db, Guid id, CancellationToken ct)
        => (from l in db.LeaveRequests.AsNoTracking()
            join e in db.Employees.AsNoTracking() on l.EmployeeId equals e.Id
            join d in db.Departments.AsNoTracking() on e.DepartmentId equals d.Id
            where l.Id == id
            select new LeaveItem(
                l.Id, l.EmployeeId, e.Code, e.FullName, d.Name,
                l.FromDate, l.ToDate, l.Status))
            .FirstOrDefaultAsync(ct);

    private static LeaveError NotFound()
        => new("LEAVE_NOT_FOUND", "Khong tim thay don nghi phep.", 404);

    private static IResult OutOfScope()
        => Results.Problem(statusCode: StatusCodes.Status403Forbidden,
            title: "OUT_OF_SCOPE", detail: "Nhan vien nam ngoai pham vi quan ly.");

    private static IResult ToProblem(LeaveError error)
        => Results.Problem(statusCode: error.StatusCode, title: error.Code, detail: error.Message);
}
