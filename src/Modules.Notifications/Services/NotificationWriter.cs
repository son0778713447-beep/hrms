using Hrms.Shared.Contracts;

namespace Hrms.Modules.Notifications.Services;

public sealed class NotificationWriter(NotificationService service) : INotificationWriter
{
    public Task WriteAsync(
        Guid recipientEmployeeId,
        string title,
        string body,
        string? link = null,
        CancellationToken ct = default)
        => service.WriteAsync(recipientEmployeeId, title, body, link, ct);
}