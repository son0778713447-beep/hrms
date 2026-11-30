namespace Hrms.Shared.Contracts;

/// <summary>Muc tai cong viec. Tinh tu TotalPercent va nguong trong cau hinh.</summary>
public enum WorkloadLevel
{
    Normal,     // < 90%
    Warning,    // 90..100%
    Overload    // > 100%
}

/// <summary>Mot phan cong, du gon de hien thi.</summary>
public sealed record AssignmentBrief(
    Guid Id,
    Guid ProjectId,
    decimal Percent,
    DateOnly From,
    DateOnly To);

/// <summary>Tai cong viec cua mot nhan vien trong khoang ngay.</summary>
public sealed record WorkloadSnapshot(
    decimal TotalPercent,
    WorkloadLevel Level,
    IReadOnlyList<AssignmentBrief> Assignments);

/// <summary>Doc thong tin nhan vien.</summary>
public interface IEmployeeLookup
{
    /// <summary>Lay mot nhan vien. Null neu khong ton tai.</summary>
    Task<EmployeeSnapshot?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Lay nhieu nhan vien cung luc - mot query, khong phai N query.
    /// Id khong ton tai thi khong co trong ket qua, khong nem loi.
    /// Danh sach rong tra danh sach rong.
    /// </summary>
    Task<IReadOnlyList<EmployeeSnapshot>> GetManyAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
}

/// <summary>Doc ky nang cua nhan vien.</summary>
public interface IEmployeeSkillLookup
{
    /// <summary>Ky nang da duyet cua mot nhan vien. Chua duyet thi khong tra ve.</summary>
    Task<IReadOnlyList<EmployeeSkillSnapshot>> GetSkillsAsync(
        Guid employeeId, CancellationToken ct = default);
}

/// <summary>Doc thong tin du an.</summary>
public interface IProjectLookup
{
    /// <summary>
    /// Lay mot du an. Null neu khong ton tai.
    /// Kiem du an con hieu luc bang cach doc ProjectSnapshot.IsActive,
    /// khong con IsActiveAsync.
    /// </summary>
    Task<ProjectSnapshot?> GetAsync(Guid id, CancellationToken ct = default);
}

/// <summary>Yeu cau ky nang cua du an - dau vao cua thuat toan cham diem.</summary>
public interface IProjectRequirementLookup
{
    /// <summary>Ky nang du an can, kem cap toi thieu va trong so.</summary>
    Task<IReadOnlyList<ProjectRequirementSnapshot>> GetRequirementsAsync(
        Guid projectId, CancellationToken ct = default);
}

/// <summary>Ngay nghi phep da duyet cua nhan vien.</summary>
public interface ILeaveLookup
{
    /// <summary>
    /// Danh sach tung ngay nghi da duyet trong khoang, theo tung nhan vien.
    /// Dung cho tieu chi S2 (so ngay = Count) va BR-08 (liet ke ngay trung).
    /// Nhan vien khong nghi ngay nao van co key, danh sach rong.
    /// from &gt; to tra dictionary rong. Khoang toi da 366 ngay.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>> GetApprovedLeaveDaysAsync(
        IReadOnlyCollection<Guid> employeeIds,
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default);
}

/// <summary>Tong ty le phan cong cua nhieu nhan vien trong mot khoang ngay.</summary>
public interface IAllocationLookup
{
    /// <summary>
    /// LUON co key cho moi id truyen vao. Khong phan cong tra TotalPercent = 0,
    /// Level = Normal, Assignments rong.
    /// Id trung lap xu ly mot lan. Danh sach rong tra dictionary rong.
    /// from &gt; to tra dictionary rong. Khoang toi da 366 ngay.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetWorkloadAsync(
        IReadOnlyCollection<Guid> employeeIds,
        DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>
    /// Tai cua toan bo nhan vien thuoc mot du an. PM dung cai nay de
    /// chi thay nguoi trong du an minh phu trach.
    /// Du an khong ton tai hoac khong co nguoi tra dictionary rong.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetProjectWorkloadAsync(
        Guid projectId,
        DateOnly from, DateOnly to, CancellationToken ct = default);
}