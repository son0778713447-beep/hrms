namespace Hrms.Modules.Notifications.Data;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientEmployeeId { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReadAt { get; set; }
}