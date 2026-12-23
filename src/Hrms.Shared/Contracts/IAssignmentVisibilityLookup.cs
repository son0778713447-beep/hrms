namespace Hrms.Shared.Contracts;

/// <summary>Read-only membership, owned by Allocation; no contact or audit data.</summary>
public interface IAssignmentVisibilityLookup
{
    Task<IReadOnlyList<Guid>> EmployeeIdsAsync(IReadOnlyCollection<Guid> projectIds,
        DateOnly from, DateOnly? to = null, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> ProjectIdsAsync(Guid employeeId, DateOnly from,
        CancellationToken ct = default);
}
