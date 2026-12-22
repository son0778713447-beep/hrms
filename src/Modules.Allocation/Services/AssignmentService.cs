using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Domain;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hrms.Modules.Allocation.Services;

public sealed record CreateAssignmentRequest(
    Guid ProjectId,
    Guid EmployeeId,
    decimal AllocationPct,
    DateOnly FromDate,
    DateOnly ToDate,
    // Tuy chon: chi can khi request sinh canh bao LEAVE_OVERLAP.
    string? OverrideNote = null);

public sealed record CreateAssignmentResult(
    Guid? Id,
    RuleViolation? Error,
    RuleViolation? Warning);

public sealed record UpdateAssignmentRequest(
    decimal AllocationPct,
    DateOnly FromDate,
    DateOnly ToDate,
    // Tuy chon: chi can khi request sinh canh bao LEAVE_OVERLAP.
    string? OverrideNote = null);

public sealed class AssignmentService(
    AllocDbContext db,
    IEmployeeLookup employees,
    IProjectLookup projects,
    ILeaveLookup leaves,
    INotificationWriter notifications,
    ILogger<AssignmentService> logger)
{
    public async Task<CreateAssignmentResult> CreateAsync(
        CreateAssignmentRequest req, Guid actorId, CancellationToken ct = default)
    {
        // BR-02, BR-03: kiem tra thuan, khong can database.
        var bad = AssignmentRules.CheckPercent(req.AllocationPct)
                  ?? AssignmentRules.CheckRange(req.FromDate, req.ToDate);
        if (bad is not null)
            return new CreateAssignmentResult(null, bad, null);

        // BR-05: nhan vien phai ton tai va con hoat dong.
        var employee = await employees.GetAsync(req.EmployeeId, ct);
        if (employee is null)
            return new CreateAssignmentResult(null,
                new RuleViolation("EMPLOYEE_NOT_FOUND",
                    "Khong tim thay nhan vien."), null);
        if (!employee.IsActive)
            return new CreateAssignmentResult(null,
                new RuleViolation("EMPLOYEE_INACTIVE",
                    $"Nhan vien {employee.Code} da nghi viec."), null);

        // BR-06 va BR-04: du an phai dang chay va khoang ngay phai nam trong du an.
        var project = await projects.GetAsync(req.ProjectId, ct);
        if (project is null)
            return new CreateAssignmentResult(null,
                new RuleViolation("PROJECT_NOT_FOUND",
                    "Khong tim thay du an."), null);
        if (project.Status != ProjectStatus.DangChay || !project.IsActive)
            return new CreateAssignmentResult(null,
                new RuleViolation("PROJECT_CLOSED",
                    $"Du an {project.Code} dang o trang thai {project.Status}."), null);
        if (req.FromDate < project.StartDate || req.ToDate > project.EndDate)
            return new CreateAssignmentResult(null,
                new RuleViolation("ASSIGN_OUTSIDE_PROJECT",
                    $"Phan cong phai nam trong khoang " +
                    $"{project.StartDate:dd/MM/yyyy} - {project.EndDate:dd/MM/yyyy}."),
                null);

        var candidate = new AllocationSlice(
            Guid.NewGuid(), req.EmployeeId, req.ProjectId,
            req.AllocationPct, req.FromDate, req.ToDate, true);

        var existing = await LoadSlicesAsync(req.EmployeeId, ct);

        // BR-07: khong trung phan cong trong cung du an.
        var dup = AssignmentRules.CheckDuplicate(existing, candidate);
        if (dup is not null)
            return new CreateAssignmentResult(null, dup, null);

        // BR-01 va BR-10: tong ty le khong vuot 100%.
        var overload = AssignmentRules.CheckOverload(existing, candidate);
        if (overload is not null)
            return new CreateAssignmentResult(null, overload, null);

        // BR-08: trung ngay nghi phep da duyet thi van luu, chi canh bao.
        var leaveDays = await leaves.GetApprovedLeaveDaysAsync(
            [req.EmployeeId], req.FromDate, req.ToDate, ct);

        var warning = leaveDays.TryGetValue(req.EmployeeId, out var days) && days.Count > 0
            ? new RuleViolation("LEAVE_OVERLAP",
                $"Phan cong trung {days.Count} ngay nghi phep da duyet: " +
                string.Join(", ", days.Select(d => d.ToString("dd/MM/yyyy"))) + ".")
            : null;

        // Chan TRUOC khi tao entity. Dat sau SaveChangesAsync thi lan goi dau
        // da ghi mot dong, lan goi lai se dung BR-07 va tra 409 kho hieu.
        var overrideError = AssignmentRules.CheckOverrideNote(
            req.OverrideNote, warning is not null);
        if (overrideError is not null)
            return new CreateAssignmentResult(null, overrideError, null);

        var stamp = AssignmentRules.ResolveOverride(
            warning is not null, req.OverrideNote, actorId, DateTimeOffset.UtcNow);

        var entity = new Assignment
        {
            Id = candidate.Id,
            ProjectId = req.ProjectId,
            EmployeeId = req.EmployeeId,
            AllocationPct = req.AllocationPct,
            FromDate = req.FromDate,
            ToDate = req.ToDate,
            IsActive = true,
            OverrideNote = stamp?.Note,
            OverrideAt = stamp?.At,
            OverrideBy = stamp?.By
        };

        db.Assignments.Add(entity);
        await db.SaveChangesAsync(ct);

        await SafeNotifyAsync(
            req.EmployeeId,
            "Phân công mới",
            $"Bạn được phân công vào dự án {project.Code} - {project.Name} " +
            $"với tỷ lệ {req.AllocationPct:0}% từ {req.FromDate:dd/MM/yyyy} đến {req.ToDate:dd/MM/yyyy}.",
            "/profile", ct);

        return new CreateAssignmentResult(entity.Id, null, warning);
    }

    public async Task<CreateAssignmentResult> UpdateAsync(
        Guid id, UpdateAssignmentRequest req, Guid actorId, CancellationToken ct = default)
    {
        var entity = await db.Assignments.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (entity is null)
            return new CreateAssignmentResult(null,
                new RuleViolation("ASSIGNMENT_NOT_FOUND",
                    "Khong tim thay phan cong."), null);
        if (!entity.IsActive)
            return new CreateAssignmentResult(null,
                new RuleViolation("ASSIGNMENT_ALREADY_CANCELLED",
                    "Phan cong da bi huy, khong the sua."), null);

        // BR-02, BR-03
        var bad = AssignmentRules.CheckPercent(req.AllocationPct)
                  ?? AssignmentRules.CheckRange(req.FromDate, req.ToDate);
        if (bad is not null)
            return new CreateAssignmentResult(null, bad, null);

        // BR-05: nhan vien khong doi nhung co the da nghi viec tu luc tao.
        var employee = await employees.GetAsync(entity.EmployeeId, ct);
        if (employee is null)
            return new CreateAssignmentResult(null,
                new RuleViolation("EMPLOYEE_NOT_FOUND",
                    "Khong tim thay nhan vien."), null);
        if (!employee.IsActive)
            return new CreateAssignmentResult(null,
                new RuleViolation("EMPLOYEE_INACTIVE",
                    $"Nhan vien {employee.Code} da nghi viec."), null);

        // BR-06 va BR-04
        var project = await projects.GetAsync(entity.ProjectId, ct);
        if (project is null)
            return new CreateAssignmentResult(null,
                new RuleViolation("PROJECT_NOT_FOUND",
                    "Khong tim thay du an."), null);
        if (project.Status != ProjectStatus.DangChay || !project.IsActive)
            return new CreateAssignmentResult(null,
                new RuleViolation("PROJECT_CLOSED",
                    $"Du an {project.Code} dang o trang thai {project.Status}."), null);
        if (req.FromDate < project.StartDate || req.ToDate > project.EndDate)
            return new CreateAssignmentResult(null,
                new RuleViolation("ASSIGN_OUTSIDE_PROJECT",
                    $"Phan cong phai nam trong khoang " +
                    $"{project.StartDate:dd/MM/yyyy} - {project.EndDate:dd/MM/yyyy}."),
                null);

        // BR-09: candidate mang chinh Id cua ban ghi dang sua, nen CheckDuplicate
        // va OverlapDetector (a.Id != candidate.Id) tu loai no khoi tap so sanh.
        var candidate = new AllocationSlice(
            entity.Id, entity.EmployeeId, entity.ProjectId,
            req.AllocationPct, req.FromDate, req.ToDate, true);

        var existing = await LoadSlicesAsync(entity.EmployeeId, ct);

        var dup = AssignmentRules.CheckDuplicate(existing, candidate);
        if (dup is not null)
            return new CreateAssignmentResult(null, dup, null);

        var overload = AssignmentRules.CheckOverload(existing, candidate);
        if (overload is not null)
            return new CreateAssignmentResult(null, overload, null);

        // BR-08
        var leaveDays = await leaves.GetApprovedLeaveDaysAsync(
            [entity.EmployeeId], req.FromDate, req.ToDate, ct);

        var warning = leaveDays.TryGetValue(entity.EmployeeId, out var days) && days.Count > 0
            ? new RuleViolation("LEAVE_OVERLAP",
                $"Phan cong trung {days.Count} ngay nghi phep da duyet: " +
                string.Join(", ", days.Select(d => d.ToString("dd/MM/yyyy"))) + ".")
            : null;

        var overrideError = AssignmentRules.CheckOverrideNote(
            req.OverrideNote, warning is not null);
        if (overrideError is not null)
            return new CreateAssignmentResult(null, overrideError, null);

        // Co canh bao thi ghi lai nguoi bam; khong con canh bao thi xoa ca ba truong.
        var stamp = AssignmentRules.ResolveOverride(
            warning is not null, req.OverrideNote, actorId, DateTimeOffset.UtcNow);

        entity.AllocationPct = req.AllocationPct;
        entity.FromDate = req.FromDate;
        entity.ToDate = req.ToDate;
        entity.OverrideNote = stamp?.Note;
        entity.OverrideAt = stamp?.At;
        entity.OverrideBy = stamp?.By;

        await db.SaveChangesAsync(ct);
        await SafeNotifyAsync(
            entity.EmployeeId,
            "Phân công đã thay đổi",
            $"Phân công dự án {project.Code} - {project.Name} được cập nhật thành " +
            $"{req.AllocationPct:0}% từ {req.FromDate:dd/MM/yyyy} đến {req.ToDate:dd/MM/yyyy}.",
            "/profile", ct);
        return new CreateAssignmentResult(entity.Id, null, warning);
    }

    public async Task<(Guid? Id, DateTimeOffset? CancelledAt, RuleViolation? Error)> CancelAsync(
        Guid id, CancellationToken ct = default)
    {
        var entity = await db.Assignments.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            return (null, null, new RuleViolation("ASSIGNMENT_NOT_FOUND", "Khong tim thay phan cong."));
        if (!entity.IsActive)
            return (null, null, new RuleViolation("ASSIGNMENT_ALREADY_CANCELLED", "Phan cong nay da bi huy."));

        entity.IsActive = false;
        entity.CancelledAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var project = await projects.GetAsync(entity.ProjectId, ct);
        var projectText = project is null ? entity.ProjectId.ToString() : $"{project.Code} - {project.Name}";

        await SafeNotifyAsync(
            entity.EmployeeId,
            "Phân công đã hủy",
            $"Phân công của bạn tại dự án {projectText} đã được hủy.",
            "/profile", ct);

        return (entity.Id, entity.CancelledAt, null);
    }

    private async Task<List<AllocationSlice>> LoadSlicesAsync(
        Guid employeeId, CancellationToken ct)
        => await db.Assignments
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.IsActive)
            .Select(a => new AllocationSlice(
                a.Id, a.EmployeeId, a.ProjectId,
                a.AllocationPct, a.FromDate, a.ToDate, a.IsActive))
            .ToListAsync(ct);

    private async Task SafeNotifyAsync(
    Guid employeeId, string title, string body, string link, CancellationToken ct)
    {
        try
        {
            await notifications.WriteAsync(employeeId, title, body, link, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Khong ghi duoc thong bao cho {EmployeeId}", employeeId);
        }
    }
}

