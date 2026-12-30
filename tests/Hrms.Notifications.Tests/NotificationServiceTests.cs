using Hrms.Modules.Notifications.Data;
using Hrms.Modules.Notifications.Services;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Notifications.Tests;

public class NotificationServiceTests
{
    private static readonly Guid Emp1 = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid Emp2 = Guid.Parse("11111111-1111-1111-1111-111111111102");

    private static (NtfDbContext Db, NotificationService Svc) Make()
    {
        var opts = new DbContextOptionsBuilder<NtfDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new NtfDbContext(opts);
        return (db, new NotificationService(db));
    }

    // Ca 1: Ghi 3 thong bao cung nguoi, khac thoi diem -> moi nhat truoc
    [Fact]
    public async Task Ghi_3_thong_bao_list_tra_moi_nhat_truoc()
    {
        var (db, svc) = Make();
        var t0 = DateTimeOffset.UtcNow;
        db.Notifications.AddRange(
            new Notification { Id = Guid.NewGuid(), RecipientEmployeeId = Emp1, Title = "Cu", Body = "B", CreatedAt = t0.AddMinutes(-2) },
            new Notification { Id = Guid.NewGuid(), RecipientEmployeeId = Emp1, Title = "Giua", Body = "B", CreatedAt = t0.AddMinutes(-1) },
            new Notification { Id = Guid.NewGuid(), RecipientEmployeeId = Emp1, Title = "Moi", Body = "B", CreatedAt = t0 });
        await db.SaveChangesAsync();

        var res = await svc.ListAsync(Emp1);

        Assert.Equal(new[] { "Moi", "Giua", "Cu" }, res.Items.Select(x => x.Title));
    }

    // Ca 2: unreadOnly=true chi tra chua doc; unreadCount van la tong chua doc
    [Fact]
    public async Task UnreadOnly_chi_tra_chua_doc_va_unreadCount_la_tong_chua_doc()
    {
        var (db, svc) = Make();
        var t0 = DateTimeOffset.UtcNow;
        db.Notifications.AddRange(
            new Notification { Id = Guid.NewGuid(), RecipientEmployeeId = Emp1, Title = "A", Body = "B", IsRead = false, CreatedAt = t0 },
            new Notification { Id = Guid.NewGuid(), RecipientEmployeeId = Emp1, Title = "B", Body = "B", IsRead = true,  CreatedAt = t0.AddMinutes(-1) },
            new Notification { Id = Guid.NewGuid(), RecipientEmployeeId = Emp1, Title = "C", Body = "B", IsRead = false, CreatedAt = t0.AddMinutes(-2) });
        await db.SaveChangesAsync();

        var res = await svc.ListAsync(Emp1, unreadOnly: true);

        Assert.Equal(new[] { "A", "C" }, res.Items.Select(x => x.Title));
        Assert.Equal(2, res.UnreadCount);
    }

    // Ca 3: Mark read dung chu -> IsRead=true, ReadAt set; goi lai van idempotent
    [Fact]
    public async Task MarkRead_dung_chu_va_idempotent()
    {
        var (_, svc) = Make();
        var id = await svc.WriteAsync(Emp1, "T", "B");

        var first = await svc.MarkReadAsync(Emp1, id);
        Assert.NotNull(first);
        Assert.True(first!.IsRead);
        Assert.NotNull(first.ReadAt);

        var second = await svc.MarkReadAsync(Emp1, id);
        Assert.NotNull(second);
        Assert.True(second!.IsRead);
        Assert.Equal(first.ReadAt, second.ReadAt);
    }

    // Ca 4: Mark read thong bao nguoi khac -> null, khong doi du lieu
    [Fact]
    public async Task MarkRead_thong_bao_nguoi_khac_tra_null_va_khong_doi_du_lieu()
    {
        var (db, svc) = Make();
        var id = await svc.WriteAsync(Emp1, "T", "B");

        var res = await svc.MarkReadAsync(Emp2, id);

        Assert.Null(res);
        var entity = await db.Notifications.FirstAsync(x => x.Id == id);
        Assert.False(entity.IsRead);
        Assert.Null(entity.ReadAt);
    }

    // Ca 5: read-all chi doi cua minh, tra dung so
    [Fact]
    public async Task MarkAllRead_chi_doi_cua_minh_va_tra_dung_so()
    {
        var (_, svc) = Make();
        await svc.WriteAsync(Emp1, "1", "B");
        await svc.WriteAsync(Emp1, "2", "B");
        await svc.WriteAsync(Emp2, "3", "B");

        var updated = await svc.MarkAllReadAsync(Emp1);

        Assert.Equal(2, updated);
        Assert.Equal(0, await svc.UnreadCountAsync(Emp1));
        Assert.Equal(1, await svc.UnreadCountAsync(Emp2));
    }

    // Ca 6: Limit bien 1, 100
    [Fact]
    public async Task Limit_bien_1_va_100()
    {
        var (_, svc) = Make();
        for (var i = 0; i < 105; i++)
            await svc.WriteAsync(Emp1, $"T{i}", "B");

        Assert.Single((await svc.ListAsync(Emp1, limit: 1)).Items);
        Assert.Equal(100, (await svc.ListAsync(Emp1, limit: 100)).Items.Count);
    }
}