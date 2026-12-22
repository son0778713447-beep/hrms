using Hrms.Modules.Notifications.Data;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Notifications.Services;

public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Body,
    string? Link,
    bool IsRead,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);

public sealed record NotificationListResult(
    IReadOnlyList<NotificationDto> Items,
    int UnreadCount);

public sealed record MarkReadResult(
    Guid Id,
    bool IsRead,
    DateTimeOffset? ReadAt);

public sealed class NotificationService(NtfDbContext db)
{
    public async Task<Guid> WriteAsync(
        Guid recipientEmployeeId,
        string title,
        string body,
        string? link = null,
        CancellationToken ct = default)
    {
        if (recipientEmployeeId == Guid.Empty)
            throw new ArgumentException("RecipientEmployeeId khong duoc rong.", nameof(recipientEmployeeId));

        var entity = new Notification
        {
            Id = Guid.NewGuid(),
            RecipientEmployeeId = recipientEmployeeId,
            Title = Truncate(title, 200),
            Body = Truncate(body, 1000),
            Link = string.IsNullOrWhiteSpace(link) ? null : Truncate(link, 300),
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Notifications.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity.Id;
    }

    public async Task<NotificationListResult> ListAsync(
        Guid recipientEmployeeId,
        bool unreadOnly = false,
        int limit = 50,
        CancellationToken ct = default)
    {
        var unreadCount = await db.Notifications
            .AsNoTracking()
            .CountAsync(x => x.RecipientEmployeeId == recipientEmployeeId && !x.IsRead, ct);

        var q = db.Notifications
            .AsNoTracking()
            .Where(x => x.RecipientEmployeeId == recipientEmployeeId);

        if (unreadOnly)
            q = q.Where(x => !x.IsRead);

        var items = await q
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .Select(x => new NotificationDto(
                x.Id, x.Title, x.Body, x.Link,
                x.IsRead, x.CreatedAt, x.ReadAt))
            .ToListAsync(ct);

        return new NotificationListResult(items, unreadCount);
    }

    public Task<int> UnreadCountAsync(Guid recipientEmployeeId, CancellationToken ct = default)
        => db.Notifications
            .AsNoTracking()
            .CountAsync(x => x.RecipientEmployeeId == recipientEmployeeId && !x.IsRead, ct);

    public async Task<MarkReadResult?> MarkReadAsync(
        Guid recipientEmployeeId, Guid id, CancellationToken ct = default)
    {
        // Loc dong thoi theo Id va RecipientEmployeeId de khong doc trom thong bao nguoi khac.
        var entity = await db.Notifications
            .FirstOrDefaultAsync(x => x.Id == id && x.RecipientEmployeeId == recipientEmployeeId, ct);

        if (entity is null)
            return null;

        if (!entity.IsRead)
        {
            entity.IsRead = true;
            entity.ReadAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
        }

        return new MarkReadResult(entity.Id, entity.IsRead, entity.ReadAt);
    }

    public async Task<int> MarkAllReadAsync(
        Guid recipientEmployeeId, CancellationToken ct = default)
    {
        // Khong dung ExecuteUpdateAsync de test EF InMemory chay duoc.
        var unread = await db.Notifications
            .Where(x => x.RecipientEmployeeId == recipientEmployeeId && !x.IsRead)
            .ToListAsync(ct);

        if (unread.Count == 0)
            return 0;

        var now = DateTimeOffset.UtcNow;
        foreach (var item in unread)
        {
            item.IsRead = true;
            item.ReadAt = now;
        }

        await db.SaveChangesAsync(ct);
        return unread.Count;
    }

    private static string Truncate(string value, int maxLen)
    {
        var trimmed = value.Trim();
        return trimmed.Length <= maxLen ? trimmed : trimmed[..maxLen];
    }
}