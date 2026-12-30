using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.Text.Json;
 
namespace Hrms.Modules.Projects.Data;
 
public sealed class ProjDbContext(DbContextOptions<ProjDbContext> options, IHttpContextAccessor? http = null)
    : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectRequirement> Requirements => Set<ProjectRequirement>();
    public DbSet<ProjectAudit> ProjectAudits => Set<ProjectAudit>();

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
        if (ChangeTracker.Entries<ProjectAudit>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Project audit is append-only.");
        var actor = Guid.TryParse(http?.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
        foreach (var entry in ChangeTracker.Entries().Where(e => e.Entity is Project or ProjectRequirement
                     && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray())
        {
            ProjectAudits.Add(new ProjectAudit
            {
                ProjectId = entry.Entity is Project project ? project.Id : ((ProjectRequirement)entry.Entity).ProjectId,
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
        b.HasDefaultSchema("proj");

        b.Entity<ProjectAudit>(e =>
        {
            e.ToTable("project_audits");
            e.HasKey(x => x.Id);
            e.Property(x => x.EntityType).HasMaxLength(40);
            e.Property(x => x.Action).HasMaxLength(32);
            e.Property(x => x.ActorKind).HasMaxLength(16);
            e.HasIndex(x => new { x.ProjectId, x.OccurredAt });
        });
 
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
