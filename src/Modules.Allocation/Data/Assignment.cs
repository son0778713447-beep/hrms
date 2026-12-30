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

    /// <summary>
    /// Ly do bo qua canh bao LEAVE_OVERLAP. Null khi khong co canh bao.
    /// Do dai toi thieu do AssignmentRules va CHECK cua database kiem.
    /// </summary>
    public string? OverrideNote { get; set; }

    /// <summary>Thoi diem nguoi quan ly xac nhan bo qua canh bao.</summary>
    public DateTimeOffset? OverrideAt { get; set; }

    /// <summary>
    /// Ma nguoi dung bam xac nhan. Lay tu claim sub cua token,
    /// khong lay tu body - client khai minh la ai thi vo nghia.
    /// </summary>
    public Guid? OverrideBy { get; set; }
}
