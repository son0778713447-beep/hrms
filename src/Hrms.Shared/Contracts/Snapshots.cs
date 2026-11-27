namespace Hrms.Shared.Contracts;

// Anh chup du lieu tai thoi diem truy van, KHONG phai entity.

/// <summary>Ho so nhan vien.</summary>
public sealed record EmployeeSnapshot(
    Guid Id,
    string Code,
    string FullName,
    Guid DepartmentId,
    string DepartmentName,
    string PositionName,
    bool IsActive,
    DateOnly JoinedDate);          // tie-break 3 cua thuat toan cham diem

/// <summary>Mot ky nang cua nhan vien, kem cap do.</summary>
public sealed record EmployeeSkillSnapshot(
    Guid SkillId,
    string SkillName,
    int Level,                      // 1..5
    decimal Years);

/// <summary>Anh chup du an.</summary>
public sealed record ProjectSnapshot(
    Guid Id,
    string Code,
    string Name,
    string Status,                  // Nhap | DangChay | TamDung | DaDong | DaHuy
    DateOnly StartDate,
    DateOnly EndDate,
    Guid ProjectManagerId,          // PM chi thay du an co id nay = minh
    string? RequiredPositionName,   // null = du an khong khai bao -> bo tieu chi S4
    bool IsActive);                 // thay cho IsActiveAsync da bo

/// <summary>Du an can ky nang gi, cap may, trong so bao nhieu.</summary>
public sealed record ProjectRequirementSnapshot(
    Guid SkillId,
    string SkillName,
    int MinLevel,
    decimal Weight,                 // 1..5
    int Headcount);