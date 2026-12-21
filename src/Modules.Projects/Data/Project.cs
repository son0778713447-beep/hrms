using Hrms.Shared.Contracts;
namespace Hrms.Modules.Projects.Data;
 
/// <summary>
/// Du an. Khong co khoa ngoai sang org.employees —
/// project_manager_id chi la Guid tham chieu, kiem tra qua IEmployeeLookup
/// khi that su can.
/// </summary>
public sealed class Project
{
    public Guid Id { get; set; }
 
    public string Code { get; set; } = string.Empty;
 
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhap | DangChay | TamDung | DaDong | DaHuy</summary>
    public ProjectStatus Status { get; set; } = ProjectStatus.Nhap;

    public DateOnly StartDate { get; set; }
 
    public DateOnly EndDate { get; set; }
 
    public Guid ProjectManagerId { get; set; }
 
    /// <summary>Null nghia la du an khong khai bao vi tri can.</summary>
    public string? RequiredPositionName { get; set; }
 
    public bool IsActive { get; set; } = true;
 
    public List<ProjectRequirement> Requirements { get; set; } = [];
}
