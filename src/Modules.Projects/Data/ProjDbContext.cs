using Microsoft.EntityFrameworkCore;
 
namespace Hrms.Modules.Projects.Data;
 
public sealed class ProjDbContext(DbContextOptions<ProjDbContext> options)
    : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectRequirement> Requirements => Set<ProjectRequirement>();
 
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("proj");
 
        b.Entity<Project>(e =>
        {
            e.ToTable("projects", t =>
            {
                t.HasCheckConstraint("ck_projects_status",
                    "[status] IN ('Nhap','DangChay','TamDung','DaDong','DaHuy')");
                t.HasCheckConstraint("ck_projects_range",
                    "[start_date] < [end_date]");
            });
 
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(20).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(x => x.RequiredPositionName).HasMaxLength(120);

            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.Property(x => x.ProjectManagerId).HasColumnName("project_manager_id");
            e.Property(x => x.RequiredPositionName).HasColumnName("required_position_name");
            e.Property(x => x.IsActive).HasColumnName("is_active");
 
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => new { x.ProjectManagerId, x.IsActive });
        });
 
        b.Entity<ProjectRequirement>(e =>
        {
            e.ToTable("project_requirements", t =>
            {
                t.HasCheckConstraint("ck_req_min_level",
                    "[min_level] BETWEEN 1 AND 5");
                t.HasCheckConstraint("ck_req_weight",
                    "[weight] >= 1 AND [weight] <= 5");
                t.HasCheckConstraint("ck_req_headcount",
                    "[headcount] >= 1");
            });
 
            e.HasKey(x => x.Id);
            e.Property(x => x.SkillName).HasMaxLength(80).IsRequired();
            e.Property(x => x.Weight).HasPrecision(3, 2);

            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ProjectId).HasColumnName("project_id");
            e.Property(x => x.SkillId).HasColumnName("skill_id");
            e.Property(x => x.SkillName).HasColumnName("skill_name");
            e.Property(x => x.MinLevel).HasColumnName("min_level");
            e.Property(x => x.Weight).HasColumnName("weight");
            e.Property(x => x.Headcount).HasColumnName("headcount");
 
            e.HasOne(x => x.Project)
             .WithMany(p => p.Requirements)
             .HasForeignKey(x => x.ProjectId)
             .OnDelete(DeleteBehavior.Cascade);
 
            e.HasIndex(x => new { x.ProjectId, x.SkillId }).IsUnique();
        });
 
        SeedData.Apply(b);
    }
}
