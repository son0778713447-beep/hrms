using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Allocation.Data;

public sealed class AllocDbContext(DbContextOptions<AllocDbContext> options)
    : DbContext(options)
{
    public DbSet<Assignment> Assignments => Set<Assignment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("alloc");

        b.Entity<Assignment>(e =>
        {
            e.ToTable("assignments", t =>
            {
                t.HasCheckConstraint("ck_assignments_pct",
                    "[allocation_pct] >= 5 AND [allocation_pct] <= 100");
                t.HasCheckConstraint("ck_assignments_range",
                    "[from_date] < [to_date]");
            });

            e.HasKey(x => x.Id);
            e.Property(x => x.AllocationPct).HasPrecision(5, 2);
            e.Property(x => x.FromDate).IsRequired();
            e.Property(x => x.ToDate).IsRequired();

            // Truy van tai luon loc theo nhan vien + khoang ngay,
            // nen index dat dung thu tu do.
            e.HasIndex(x => new { x.EmployeeId, x.FromDate, x.ToDate });
            e.HasIndex(x => new { x.ProjectId, x.IsActive });
        });

        SeedData.Apply(b);
    }
}
