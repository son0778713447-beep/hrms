using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.Text.Json;

namespace Hrms.Modules.Organization.Data;

public sealed class OrgDbContext(DbContextOptions<OrgDbContext> options, IHttpContextAccessor? http = null)
    : DbContext(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<EmployeeSkill> EmployeeSkills => Set<EmployeeSkill>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<EmployeeAudit> EmployeeAudits => Set<EmployeeAudit>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RecordAudits();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RecordAudits();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void RecordAudits()
    {
        ChangeTracker.DetectChanges();
        if (ChangeTracker.Entries<EmployeeAudit>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Employee audit is append-only.");
        var actor = Guid.TryParse(http?.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
        foreach (var entry in ChangeTracker.Entries().Where(e => e.Entity is Employee or EmployeeSkill
                     && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray())
        {
            EmployeeAudits.Add(new EmployeeAudit
            {
                EmployeeId = entry.Entity is Employee employee ? employee.Id : ((EmployeeSkill)entry.Entity).EmployeeId,
                EntityType = entry.Metadata.ClrType.Name,
                Action = entry.State.ToString(), ActorId = actor, ActorKind = actor == Guid.Empty ? "System" : "User",
                BeforeJson = entry.State == EntityState.Added ? null : JsonSerializer.Serialize(
                    entry.OriginalValues.Properties.ToDictionary(p => p.Name, p => entry.OriginalValues[p])),
                AfterJson = entry.State == EntityState.Deleted ? null : JsonSerializer.Serialize(
                    entry.CurrentValues.Properties.ToDictionary(p => p.Name, p => entry.CurrentValues[p])),
            });
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("org");

        b.Entity<EmployeeAudit>(e =>
        {
            e.ToTable("employee_audits");
            e.HasKey(x => x.Id);
            e.Property(x => x.EntityType).HasMaxLength(40);
            e.Property(x => x.Action).HasMaxLength(32);
            e.Property(x => x.ActorKind).HasMaxLength(16);
            e.HasIndex(x => new { x.EmployeeId, x.OccurredAt });
        });

        b.Entity<Department>(e =>
        {
            e.ToTable("departments");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(20).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active");

            e.HasIndex(x => x.Code)
             .IsUnique()
             .HasDatabaseName("ux_departments_code");
        });

        b.Entity<Employee>(e =>
        {
            e.ToTable("employees");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(20).IsRequired();
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(200).IsRequired();
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.PositionName).HasColumnName("position_name").HasMaxLength(120).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(200);
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(30);
            e.Property(x => x.JoinedDate).HasColumnName("joined_date");

            e.HasIndex(x => x.Code)
             .IsUnique()
             .HasDatabaseName("ux_employees_code");

            e.HasIndex(x => x.DepartmentId)
             .HasDatabaseName("ix_employees_department_id");

            e.HasOne(x => x.Department)
             .WithMany(d => d.Employees)
             .HasForeignKey(x => x.DepartmentId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Skill>(e =>
        {
            e.ToTable("skills");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(80).IsRequired();

            e.HasIndex(x => x.Name)
             .IsUnique()
             .HasDatabaseName("ux_skills_name");
        });

        b.Entity<EmployeeSkill>(e =>
        {
            e.ToTable("employee_skills", t =>
                t.HasCheckConstraint("ck_employee_skills_level",
                                     "[level] BETWEEN 1 AND 5"));

            // Khoa ghep: mot nhan vien chi co mot dong cho moi ky nang.
            e.HasKey(x => new { x.EmployeeId, x.SkillId });

            e.Property(x => x.EmployeeId).HasColumnName("employee_id");
            e.Property(x => x.SkillId).HasColumnName("skill_id");
            e.Property(x => x.Level).HasColumnName("level");
            e.Property(x => x.Years).HasColumnName("years").HasPrecision(4, 1);
            e.Property(x => x.IsApproved).HasColumnName("is_approved");

            e.HasOne(x => x.Employee)
             .WithMany(x => x.Skills)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Skill)
             .WithMany()
             .HasForeignKey(x => x.SkillId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<LeaveRequest>(e =>
        {
            e.ToTable("leave_requests");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.EmployeeId).HasColumnName("employee_id");
            e.Property(x => x.FromDate).HasColumnName("from_date");
            e.Property(x => x.ToDate).HasColumnName("to_date");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).IsRequired();

            e.HasIndex(x => new { x.EmployeeId, x.FromDate, x.ToDate })
             .HasDatabaseName("ix_leave_requests_employee_dates");

            e.HasOne<Employee>()
             .WithMany()
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });
        SeedData.Apply(b);
    }
}
