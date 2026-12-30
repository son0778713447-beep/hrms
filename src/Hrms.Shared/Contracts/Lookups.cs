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

/// <summary>Tai cao nhat theo ngay va tai trung binh trong khoang ngay.</summary>
public sealed record WorkloadSnapshot(
    decimal TotalPercent,
    WorkloadLevel Level,
    IReadOnlyList<AssignmentBrief> Assignments)
{
    /// <summary>Trung binh theo ngay lich, bao gom ngay khong co phan cong.</summary>
    public decimal AveragePercent { get; init; } = TotalPercent;
}

/// <summary>Doc thong tin nhan vien.</summary>
public interface IEmployeeLookup
{
    /// <summary>Lay mot nhan vien. Null neu khong ton tai.</summary>
    Task<EmployeeSnapshot?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Nhan vien dang lam viec (IsActive). Sap theo Code.</summary>
    Task<IReadOnlyList<EmployeeSnapshot>> GetActiveAsync(CancellationToken ct = default);

    /// <summary>
    /// Lay nhieu nhan vien cung luc - mot query, khong phai N query.
    /// Id khong ton tai thi khong co trong ket qua, khong nem loi.
    /// Danh sach rong tra danh sach rong.
    /// Id trung lap xu ly mot lan.
    /// Khac GetWorkloadAsync (luon co key cho moi id): day la co y, vi ham nay
    /// tra ho so, khong co ho so thi khong co gi de tra.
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

    /// <summary>
    /// Ky nang da duyet cua nhieu nhan vien trong mot query - khong phai N query.
    /// LUON co key cho moi id truyen vao: nhan vien khong co ky nang (hoac id
    /// khong ton tai) van co key voi danh sach rong, khong nem loi.
    /// Danh sach rong tra dictionary rong. Id trung lap xu ly mot lan.
    /// Chi tra ky nang da duyet. Moi danh sach sap theo Level giam dan,
    /// roi Years giam dan.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<EmployeeSkillSnapshot>>> GetSkillsAsync(
        IReadOnlyCollection<Guid> employeeIds, CancellationToken ct = default);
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

    /// <summary>Du an dang hieu luc (IsActive). Sap theo Code.</summary>
    Task<IReadOnlyList<ProjectSnapshot>> GetActiveAsync(CancellationToken ct = default);

    /// <summary>
    /// Du an dang hieu luc ma nguoi nay phu trach (ProjectManagerId = managerId).
    /// Sap theo Code. Nguoi khong phu trach du an nao tra danh sach rong.
    /// Dung de gioi han pham vi doc cua ProjectManager, khong thay cho phan quyen.
    /// managerId la Id NHAN VIEN (claim emp_id), khong phai Id tai khoan (claim sub).
    /// </summary>
    Task<IReadOnlyList<ProjectSnapshot>> GetByManagerAsync(
        Guid managerId, CancellationToken ct = default);
}

/// <summary>Yeu cau ky nang cua du an - dau vao cua thuat toan cham diem.</summary>
public interface IProjectRequirementLookup
{
    /// <summary>Ky nang du an can, kem cap toi thieu va trong so.</summary>
    Task<IReadOnlyList<ProjectRequirementSnapshot>> GetRequirementsAsync(
        Guid projectId, CancellationToken ct = default);

    /// <summary>
    /// Yeu cau ky nang cua nhieu du an trong mot query.
    /// Du an khong co yeu cau nao van co key voi danh sach rong.
    /// Danh sach rong tra dictionary rong. Id trung lap xu ly mot lan.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<ProjectRequirementSnapshot>>> GetRequirementsAsync(
        IReadOnlyCollection<Guid> projectIds, CancellationToken ct = default);
}

/// <summary>Ngay nghi phep da duyet cua nhan vien.</summary>
public interface ILeaveLookup
{
    /// <summary>
    /// Danh sach tung ngay nghi da duyet trong khoang, theo tung nhan vien.
    /// Dung cho tieu chi S2 (so ngay = Count) va BR-08 (liet ke ngay trung).
    /// Nhan vien khong nghi ngay nao van co key, danh sach rong.
    /// Danh sach id rong tra dictionary rong. Id trung lap xu ly mot lan.
    /// Khoang qua 366 ngay thi nem ArgumentOutOfRangeException;
    /// endpoint phai tra 400 truoc khi goi.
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
    /// Id khong ton tai van co key voi 0% / Normal (khac GetManyAsync).
    /// Khoang qua 366 ngay thi nem ArgumentOutOfRangeException;
    /// endpoint phai tra 400 truoc khi goi.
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

    /// <summary>
    /// Tai cua nhan vien theo tung du an trong mot khoang.
    /// Ket qua: projectId -> (employeeId -> tai TOAN BO cua nguoi do,
    /// khong phai rieng phan trong du an). Nho vay PM nhin duoc nguoi trong
    /// du an minh quan ly co bi qua tai hay khong.
    /// Du an khong co phan cong tra dictionary rong.
    /// Nghia la: du an do van co key, gia tri la dictionary rong.
    /// Id trung lap xu ly mot lan.
    /// Danh sach rong hoac from &gt; to tra dictionary rong.
    /// Khoang toi da 366 ngay, qua thi nem ArgumentOutOfRangeException.
    /// </summary>
    // Than mac dinh tam thoi de build khong do; module Allocation se implement.
    Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<Guid, WorkloadSnapshot>>>
        GetWorkloadForProjectsAsync(
            IReadOnlyCollection<Guid> projectIds, DateOnly from, DateOnly to,
            CancellationToken ct = default)
        => throw new NotImplementedException();
}
