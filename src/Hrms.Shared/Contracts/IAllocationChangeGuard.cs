namespace Hrms.Shared.Contracts;

/// <summary>Checks current/future live assignments before changes in owning modules.</summary>
public interface IAllocationChangeGuard
{
    Task<bool> HasLiveEmployeeAssignmentsAsync(Guid employeeId, DateOnly today, CancellationToken ct = default);
    Task<bool> ConflictsWithProjectAsync(Guid projectId, DateOnly today, DateOnly start, DateOnly end,
        bool acceptingAssignments, CancellationToken ct = default);
}
