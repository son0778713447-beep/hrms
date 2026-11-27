namespace Hrms.Shared.Contracts;

// Anh chup du lieu tai thoi diem truy van, KHONG phai entity.
// Doi cau truc bang ben trong khong lam vo code nguoi goi.

/// <summary>Anh chup ho so nhan vien.</summary>
public sealed record EmployeeSnapshot(
    Guid Id,                    // khoa chinh
    string Code,                // ma nhan vien: NV001, EMP-2026-014
    string FullName,
    Guid DepartmentId,          // de loc, nhom
    string DepartmentName,      // de hien thi - denormalize co chu dich
    string PositionName,        // dung cho tieu chi S4 (phu hop vai tro)
    bool IsActive);             // false = da nghi viec, van tra cuu duoc lich su

/// <summary>Mot ky nang cua nhan vien, kem cap do.</summary>
public sealed record EmployeeSkillSnapshot(
    Guid SkillId,
    string SkillName,
    int Level,                  // 1..5
    decimal Years);             // decimal, khong phai double - tranh sai so

/// <summary>Anh chup du an.</summary>
public sealed record ProjectSnapshot(
    Guid Id,
    string Code,
    string Name,
    string Status,              // Nhap | DangChay | TamDung | DaDong | DaHuy
    DateOnly StartDate,         // DateOnly: khong co bug mui gio
    DateOnly EndDate);

/// <summary>Du an can ky nang gi, cap may, trong so bao nhieu.</summary>
public sealed record ProjectRequirementSnapshot(
    Guid SkillId,
    string SkillName,
    int MinLevel,               // cap toi thieu du an yeu cau
    decimal Weight,             // 1..5, nang nhe giua cac ky nang trong du an
    int Headcount);             // can bao nhieu nguoi co ky nang nay