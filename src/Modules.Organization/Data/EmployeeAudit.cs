namespace Hrms.Modules.Organization.Data;

public sealed class EmployeeAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public string EntityType { get; set; } = "";
    public string Action { get; set; } = "";
    public Guid ActorId { get; set; }
    public string ActorKind { get; set; } = "System";
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
}
