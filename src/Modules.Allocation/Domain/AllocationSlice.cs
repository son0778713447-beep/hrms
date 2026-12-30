namespace Hrms.Modules.Allocation.Domain;

public sealed record AllocationSlice(
    Guid Id,
    Guid EmployeeId,
    Guid ProjectId,
    decimal Percent,
    DateOnly From,
    DateOnly To,
    bool IsActive);
