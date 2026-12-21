using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Organization.Data;

public sealed class OrgDbContext(DbContextOptions<OrgDbContext> options)
    : DbContext(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<EmployeeSkill> EmployeeSkills => Set<EmployeeSkill>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("org");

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
