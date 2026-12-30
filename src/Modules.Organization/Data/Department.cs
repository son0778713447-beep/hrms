namespace Hrms.Modules.Organization.Data;

public sealed class Department
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public List<Employee> Employees { get; set; } = [];
}
