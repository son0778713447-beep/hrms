namespace Hrms.Modules.Projects.Data;

public sealed class ProjectAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string EntityType { get; set; } = "";
    public string Action { get; set; } = "";
    public Guid ActorId { get; set; }
    public string ActorKind { get; set; } = "System";
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
}
