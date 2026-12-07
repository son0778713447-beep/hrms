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
                // Bo qua canh bao thi phai viet ly do, khong duoc bam cho xong.
                t.HasCheckConstraint("ck_assignments_override_note",
                    "[override_note] IS NULL OR LEN(LTRIM(RTRIM([override_note]))) >= 10");
            });

            e.HasKey(x => x.Id);

            // Ten cot snake_case de khop quy uoc database cua nhom.
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProjectId).HasColumnName("project_id");
            e.Property(x => x.EmployeeId).HasColumnName("employee_id");
            e.Property(x => x.AllocationPct)
                .HasColumnName("allocation_pct")
                .HasPrecision(5, 2);
            e.Property(x => x.FromDate)
                .HasColumnName("from_date")
                .IsRequired();
            e.Property(x => x.ToDate)
                .HasColumnName("to_date")
                .IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
            e.Property(x => x.OverrideNote)
                .HasColumnName("override_note")
                .HasMaxLength(500);
            e.Property(x => x.OverrideAt).HasColumnName("override_at");
            e.Property(x => x.OverrideBy).HasColumnName("override_by");

            // Truy van tai luon loc theo nhan vien + khoang ngay,
            // nen index dat dung thu tu do.
            e.HasIndex(x => new { x.EmployeeId, x.FromDate, x.ToDate });
            e.HasIndex(x => new { x.ProjectId, x.IsActive });
        });

        SeedData.Apply(b);
    }
}
