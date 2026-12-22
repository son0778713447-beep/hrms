using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Notifications.Data;

public sealed class NtfDbContext(DbContextOptions<NtfDbContext> options)
    : DbContext(options)
{
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("ntf");

        b.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RecipientEmployeeId).HasColumnName("recipient_employee_id");
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(1000).IsRequired();
            e.Property(x => x.Link).HasColumnName("link").HasMaxLength(300);
            e.Property(x => x.IsRead).HasColumnName("is_read");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ReadAt).HasColumnName("read_at");

            e.HasIndex(x => new { x.RecipientEmployeeId, x.IsRead, x.CreatedAt });
        });
    }
}