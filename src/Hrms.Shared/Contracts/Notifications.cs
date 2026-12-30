namespace Hrms.Shared.Contracts;

public interface INotificationWriter
{
    Task WriteAsync(
        Guid recipientEmployeeId,
        string title,
        string body,
        string? link = null,
        CancellationToken ct = default);
}