namespace Hrms.Modules.Organization.Services;

/// <summary>Anh chup toi thieu cua mot don nghi, du de kiem trung lich.</summary>
public sealed record LeaveSnapshot(
    Guid Id, Guid EmployeeId, DateOnly FromDate, DateOnly ToDate, string Status);

/// <summary>Loi nghiep vu cua don nghi phep, kem ma HTTP.</summary>
public sealed record LeaveError(string Code, string Message, int StatusCode);

/// <summary>
/// Luat thuan cho quan ly don nghi phep: khong goi DB, khong goi lookup.
/// Endpoint doc du lieu, dua vao day, roi thuc hien neu khong co loi.
/// </summary>
public static class LeaveRules
{
    public const string Pending = "ChoDuyet";
    public const string Approved = "DaDuyet";
    public const string Rejected = "TuChoi";
    public const int MaxDays = 366;

    public static readonly IReadOnlyList<string> ValidStatuses =
        [Pending, Approved, Rejected];

    /// <summary>
    /// Nhan vien da ngung hoat dong khong duoc tao/sua/duyet don nghi moi.
    /// Don cu van xem, tu choi va xoa duoc de don sach lich su.
    /// </summary>
    public static LeaveError? CheckEmployeeActive(bool isActive)
        => isActive
            ? null
            : new("EMPLOYEE_INACTIVE",
                "Nhan vien da ngung hoat dong, khong the tao, sua hay duyet don nghi phep.", 409);

    public static LeaveError? ValidateRange(DateOnly from, DateOnly to)
    {
        if (from > to)
            return new("LEAVE_INVALID_RANGE",
                "Ngay bat dau phai truoc hoac bang ngay ket thuc.", 400);

        if (to.DayNumber - from.DayNumber + 1 > MaxDays)
            return new("LEAVE_RANGE_TOO_LONG",
                "Don nghi toi da 366 ngay.", 400);

        return null;
    }

    public static LeaveError? ValidateStatus(string? status)
        => status is not null && ValidStatuses.Contains(status)
            ? null
            : new("LEAVE_STATUS_INVALID",
                "Trang thai khong hop le. Chon ChoDuyet, DaDuyet hoac TuChoi.", 400);

    public static bool Overlaps(DateOnly aFrom, DateOnly aTo, DateOnly bFrom, DateOnly bTo)
        => aFrom <= bTo && aTo >= bFrom;

    /// <summary>
    /// Don bi tu choi khong chan don moi. Don dang cho duyet hoac da duyet
    /// trung khoang ngay voi don moi thi bi chan.
    /// </summary>
    public static LeaveError? CheckOverlap(
        Guid? excludeId, Guid employeeId, DateOnly from, DateOnly to,
        IReadOnlyList<LeaveSnapshot> existing)
    {
        var clash = existing.FirstOrDefault(l =>
            l.EmployeeId == employeeId
            && l.Id != excludeId
            && l.Status != Rejected
            && Overlaps(l.FromDate, l.ToDate, from, to));

        return clash is null
            ? null
            : new("LEAVE_OVERLAP",
                $"Trung voi don nghi khac cua nhan vien "
                + $"({clash.FromDate:dd/MM/yyyy} - {clash.ToDate:dd/MM/yyyy}, {clash.Status}).", 409);
    }

    public static LeaveError? CheckDecision(LeaveSnapshot leave)
        => leave.Status == Pending
            ? null
            : new("LEAVE_NOT_PENDING",
                "Chi duyet hoac tu choi don dang cho duyet.", 409);

    /// <summary>
    /// Nhan vien chi duoc sua hoac huy don cua chinh minh khi don con cho duyet.
    /// Don da duoc duyet hoac da bi tu choi thi chi quan ly moi thay doi duoc.
    /// </summary>
    public static LeaveError? CheckEmployeeEdit(string status)
        => status == Pending
            ? null
            : new("LEAVE_NOT_PENDING",
                "Chi sua hoac huy duoc don dang cho duyet.", 409);
}
