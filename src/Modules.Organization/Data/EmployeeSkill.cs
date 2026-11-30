namespace Hrms.Modules.Organization.Data;

public sealed class EmployeeSkill
{
    public Guid EmployeeId { get; set; }

    public Guid SkillId { get; set; }

    public Employee Employee { get; set; } = null!;

    public Skill Skill { get; set; } = null!;

    /// <summary>Cap do tu 1 den 5.</summary>
    public int Level { get; set; }

    public decimal Years { get; set; }

    /// <summary>
    /// Chi ky nang da duyet moi tra ra ngoai module.
    /// Ky nang nhan vien tu khai thi cho duyet, chua tinh khi cham diem.
    /// </summary>
    public bool IsApproved { get; set; }
}
