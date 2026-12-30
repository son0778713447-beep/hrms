using System.Security.Claims;
using Hrms.Modules.Organization.Data;
using Hrms.Modules.Organization.Services;
using Hrms.Shared.Authorization;
using Hrms.Shared.Contracts;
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
/// Don nghi phep theo dung luong cua cong ty:
/// - Nhan vien tu tao don cho chinh minh, xem don cua minh, sua/huy khi con ChoDuyet.
/// - Quan ly du an duyet/tu choi don cua nhan vien thuoc pham vi minh phu trach.
/// - Admin thay va xu ly toan bo.
/// Quan ly khong tu duyet/tu choi duoc don cua chinh minh; chi Admin duoc xu ly don cua minh.
/// Nhan vien da ngung hoat dong: khong tao/sua/duyet duoc; don cu van xem, tu choi va xoa duoc.
/// </summary>
public static class LeaveManagementEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/org/leave-requests")
            .WithTags("Organization - Leave")
            .RequireAuthorization("AnyRole");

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
        .WithSummary("Danh sach don nghi phep trong pham vi (nhan vien chi thay don cua minh)");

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
            WorkforceAccess access, IEmployeeLookup employees, CancellationToken ct) =>
        {
            var rangeError = LeaveRules.ValidateRange(request.FromDate, request.ToDate);
            if (rangeError is not null) return ToProblem(rangeError);

            var isManager = IsManager(user);
            if (!isManager)
            {
                // Nhan vien chi duoc tao don cho chinh minh; khong tao ho cho nguoi khac.
                if (WorkforceAccess.EmployeeId(user) is not { } self || request.EmployeeId != self)
                    return OutOfScope();
            }

            var employee = await employees.GetAsync(request.EmployeeId, ct);
            if (employee is null)
                return ToProblem(new LeaveError("EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.", 404));
            var activeError = LeaveRules.CheckEmployeeActive(employee.IsActive);
            if (activeError is not null) return ToProblem(activeError);

            if (isManager && !await access.CanReadEmployeeAsync(user, request.EmployeeId, ct))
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
        .WithSummary("Tao don nghi phep (nhan vien tao cho chinh minh)");

        g.MapPut("/{id:guid}", async (
            Guid id, LeaveWriteRequest request, OrgDbContext db, ClaimsPrincipal user,
            WorkforceAccess access, IEmployeeLookup employees, CancellationToken ct) =>
        {
            var entity = await db.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, ct);
            if (entity is null) return ToProblem(NotFound());

            var isManager = IsManager(user);
            if (!isManager)
            {
                // Nhan vien chi sua duoc don cua minh va chi khi don con cho duyet.
                if (WorkforceAccess.EmployeeId(user) is not { } self
                    || entity.EmployeeId != self
                    || request.EmployeeId != self)
                    return OutOfScope();
                var editError = LeaveRules.CheckEmployeeEdit(entity.Status);
                if (editError is not null) return ToProblem(editError);
            }
            else if (!await access.CanReadEmployeeAsync(user, entity.EmployeeId, ct))
            {
                return OutOfScope();
            }

            var rangeError = LeaveRules.ValidateRange(request.FromDate, request.ToDate);
            if (rangeError is not null) return ToProblem(rangeError);

            // Khong sua don cua nhan vien da nghi viec, ke ca doi chu so huu don.
            var currentEmployee = await employees.GetAsync(entity.EmployeeId, ct);
            if (currentEmployee is null)
                return ToProblem(new LeaveError("EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.", 404));
            var currentActiveError = LeaveRules.CheckEmployeeActive(currentEmployee.IsActive);
            if (currentActiveError is not null) return ToProblem(currentActiveError);

            var employee = request.EmployeeId == entity.EmployeeId
                ? currentEmployee
                : await employees.GetAsync(request.EmployeeId, ct);
            if (employee is null)
                return ToProblem(new LeaveError("EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.", 404));
            var activeError = LeaveRules.CheckEmployeeActive(employee.IsActive);
            if (activeError is not null) return ToProblem(activeError);

            if (isManager && request.EmployeeId != entity.EmployeeId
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

            var isManager = IsManager(user);
            if (!isManager)
            {
                // Nhan vien chi huy duoc don cua minh va chi khi don con cho duyet.
                if (WorkforceAccess.EmployeeId(user) is not { } self || entity.EmployeeId != self)
                    return OutOfScope();
                var editError = LeaveRules.CheckEmployeeEdit(entity.Status);
                if (editError is not null) return ToProblem(editError);
            }
            else if (!await access.CanReadEmployeeAsync(user, entity.EmployeeId, ct))
            {
                return OutOfScope();
            }

            db.LeaveRequests.Remove(entity);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        })
        .WithName("DeleteLeaveRequest")
        .WithSummary("Xoa hoac huy don nghi phep");

        g.MapPost("/{id:guid}/approve", async (
            Guid id, OrgDbContext db, ClaimsPrincipal user, WorkforceAccess access,
            IEmployeeLookup employees, CancellationToken ct)
            => await DecideAsync(id, LeaveRules.Approved, db, user, access, employees, ct))
        .RequireAuthorization("ManagerOrAdmin")
        .WithName("ApproveLeaveRequest")
        .WithSummary("Duyet don nghi phep");

        g.MapPost("/{id:guid}/reject", async (
            Guid id, OrgDbContext db, ClaimsPrincipal user, WorkforceAccess access,
            IEmployeeLookup employees, CancellationToken ct)
            => await DecideAsync(id, LeaveRules.Rejected, db, user, access, employees, ct))
        .RequireAuthorization("ManagerOrAdmin")
        .WithName("RejectLeaveRequest")
        .WithSummary("Tu choi don nghi phep");
    }

    private static bool IsManager(ClaimsPrincipal user)
        => user.IsInRole("Admin") || user.IsInRole("ProjectManager");

    private static async Task<IResult> DecideAsync(
        Guid id, string newStatus, OrgDbContext db, ClaimsPrincipal user,
        WorkforceAccess access, IEmployeeLookup employees, CancellationToken ct)
    {
        var entity = await db.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (entity is null) return ToProblem(NotFound());
        if (!await access.CanReadEmployeeAsync(user, entity.EmployeeId, ct)) return OutOfScope();

        // Chi tu choi don cua nhan vien da nghi viec; khong duyet va khong sua.
        var employee = await employees.GetAsync(entity.EmployeeId, ct);
        if (employee is null)
            return ToProblem(new LeaveError("EMPLOYEE_NOT_FOUND", "Khong tim thay nhan vien.", 404));
        if (newStatus == LeaveRules.Approved)
        {
            var activeError = LeaveRules.CheckEmployeeActive(employee.IsActive);
            if (activeError is not null) return ToProblem(activeError);
        }

        // Quan ly khong tu duyet don cua chinh minh; chuyen len Admin.
        // Admin la cap cao nhat nen duoc phep xu ly don cua minh.
        if (!user.IsInRole("Admin") && WorkforceAccess.EmployeeId(user) == entity.EmployeeId)
            return ToProblem(new LeaveError("SELF_APPROVAL",
                "Khong the tu duyet hoac tu choi don cua chinh minh.", 403));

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
