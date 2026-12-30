using Hrms.Shared.Contracts;

namespace Hrms.Api.Notifications;

public sealed class NullNotificationWriter : INotificationWriter
{
    public Task WriteAsync(Guid recipientEmployeeId, string title, string body,
        string? link = null, CancellationToken ct = default) => Task.CompletedTask;
}
