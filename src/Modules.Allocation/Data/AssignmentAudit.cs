namespace Hrms.Modules.Allocation.Data;

/// <summary>Append-only change event; snapshots retain prior override acknowledgements.</summary>
public sealed class AssignmentAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AssignmentId { get; set; }
    public string Action { get; set; } = "";
    public Guid ActorId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public string? BeforeJson { get; set; }
    public string AfterJson { get; set; } = "";
    public string? Reason { get; set; }
}
