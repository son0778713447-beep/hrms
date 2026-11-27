# Đề xuất hợp đồng dữ liệu giữa các module

**Người đề xuất:** Trần Nhật An  
**Mục đích:** chốt 3 interface cần dùng giữa module Suggestion/Allocation với các module khác, để Sơn đưa vào `Hrms.Shared` trước thứ 6.  
**Phạm vi:** chỉ gồm 3 hợp đồng dưới đây; phần implementation do module sở hữu thực hiện.

## 1. IEmployeeSkillLookup

**Cần:** danh sách kỹ năng kèm cấp độ của một nhân viên. Cần `Level` vì tiêu chí chấm điểm tính theo chênh lệch cấp. Chỉ trả các kỹ năng **đã duyệt**; kỹ năng chờ duyệt hoặc bị từ chối không trả về.

**Ai dùng:** module Suggestion (An) gọi; module Organization (Sơn) implement.

```csharp
public interface IEmployeeSkillLookup
{
    Task<IReadOnlyList<EmployeeSkillSnapshot>> GetSkillsAsync(
        Guid employeeId,
        CancellationToken ct);
}

public sealed record EmployeeSkillSnapshot(
    Guid SkillId,
    string SkillName,
    int Level,
    decimal Years);
```

## 2. IProjectRequirementLookup

**Cần:** yêu cầu kỹ năng của dự án: cấp tối thiểu, trọng số, số người.

**Ai dùng:** module Suggestion (An) gọi; module Projects (Sơn) implement.

```csharp
public interface IProjectRequirementLookup
{
    Task<IReadOnlyList<ProjectRequirementSnapshot>> GetRequirementsAsync(
        Guid projectId,
        CancellationToken ct);
}

public sealed record ProjectRequirementSnapshot(
    Guid SkillId,
    string SkillName,
    int MinLevel,
    decimal Weight,
    int Headcount);
```

## 3. IAllocationLookup (cho Quân dùng)

**Cần:** tổng tỷ lệ của nhiều nhân viên trong một khoảng, trả về dictionary. Trả dictionary vì dashboard cần 30 người một lúc. Chỉ tính phân công đang hiệu lực, theo đúng công thức tải trong `allocation-rules.md`.

**Ai dùng:** module Reporting (Quân) gọi; module Allocation (An) implement.

```csharp
public interface IAllocationLookup
{
    Task<IReadOnlyDictionary<Guid, decimal>> GetWorkloadAsync(
        IReadOnlyCollection<Guid> employeeIds,
        DateOnly from,
        DateOnly to,
        CancellationToken ct);
}
```

## Ghi chú gửi Sơn

Gửi file trước **12:00 thứ 5**, kèm câu trong nhóm chat:

> "Ba chữ ký mình cần, Sơn xem thiếu gì không."

Sơn đưa interface vào `Hrms.Shared` trước thứ 6. Namespace cụ thể do Sơn chốt khi đưa vào Shared.
