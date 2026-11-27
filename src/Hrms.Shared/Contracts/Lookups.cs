namespace Hrms.Shared.Contracts;

/// <summary>Doc thong tin nhan vien.</summary>
public interface IEmployeeLookup
{
    /// <summary>Lay mot nhan vien. Null neu khong thay.</summary>
    Task<EmployeeSnapshot?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Lay nhieu nhan vien cung luc - mot query, khong phai N query.</summary>
    Task<IReadOnlyList<EmployeeSnapshot>> GetManyAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Nhan vien co ton tai va con lam viec khong.</summary>
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
}

/// <summary>Doc ky nang cua nhan vien, kem cap do.</summary>
public interface IEmployeeSkillLookup
{
    /// <summary>Ky nang da duyet cua mot nhan vien.</summary>
    Task<IReadOnlyList<EmployeeSkillSnapshot>> GetSkillsAsync(
        Guid employeeId, CancellationToken ct = default);
}

/// <summary>Doc thong tin du an.</summary>
public interface IProjectLookup
{
    /// <summary>Lay mot du an. Null neu khong thay.</summary>
    Task<ProjectSnapshot?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Du an con hieu luc khong.</summary>
    Task<bool> IsActiveAsync(Guid id, CancellationToken ct = default);
}

/// <summary>Yeu cau ky nang cua du an - dau vao cua thuat toan cham diem.</summary>
public interface IProjectRequirementLookup
{
    /// <summary>Ky nang du an can, kem cap toi thieu va trong so.</summary>
    Task<IReadOnlyList<ProjectRequirementSnapshot>> GetRequirementsAsync(
        Guid projectId, CancellationToken ct = default);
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
    string Level,
    IReadOnlyList<AssignmentBrief> Assignments);

/// <summary>Tong ty le phan cong cua nhieu nhan vien trong mot khoang ngay.</summary>
public interface IAllocationLookup
{
    /// <summary>Luon co key cho moi id truyen vao. Khong phan cong = 0.</summary>
    Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetWorkloadAsync(
        IReadOnlyCollection<Guid> employeeIds,
        DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>Tai cua toan bo nhan vien thuoc mot du an. PM dung cai nay.</summary>
    Task<IReadOnlyDictionary<Guid, WorkloadSnapshot>> GetProjectWorkloadAsync(
        Guid projectId,
        DateOnly from, DateOnly to, CancellationToken ct = default);
}