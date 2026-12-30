namespace Hrms.Modules.Projects.Data;

public sealed class ProjectRequirement
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Project Project { get; set; } = null!;

    /// <summary>Tro toi org.skills.id ben module Organization.</summary>
    public Guid SkillId { get; set; }

    /// <summary>
    /// Ban sao ten ky nang. Module Organization so huu du lieu goc;
    /// o day giu mot ban chi doc de khong phai goi sang moi lan doc.
    /// Ten ky nang khong doi sau khi seed.
    /// </summary>
    public string SkillName { get; set; } = string.Empty;

    public int MinLevel { get; set; }

    /// <summary>Trong so 1..5 khi cham diem.</summary>
    public decimal Weight { get; set; }

    public int Headcount { get; set; }
}