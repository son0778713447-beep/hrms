namespace Hrms.Modules.Allocation.Data;

/// <summary>
/// Mot phan cong: nhan vien E lam du an P voi ty le X trong khoang ngay.
/// Khong co khoa ngoai sang org.employees hay proj.projects -
/// moi module giu du lieu cua minh, tham chieu qua lookup.
/// </summary>
public sealed class Assignment
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid EmployeeId { get; set; }

    /// <summary>Ty le tham gia, boi so cua 5, tu 5 den 100.</summary>
    public decimal AllocationPct { get; set; }

    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Huy mem: giu dong de tra cuu, khong tinh vao tai.</summary>
    public DateTimeOffset? CancelledAt { get; set; }
}
