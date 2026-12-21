namespace Hrms.Modules.Organization.Data;

public sealed class Employee
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public Guid DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    public string PositionName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    /// <summary>Dung lam tieu chi pha hoa thu ba cua thuat toan cham diem.</summary>
    public DateOnly JoinedDate { get; set; }

    public List<EmployeeSkill> Skills { get; set; } = [];
}
