namespace Hrms.Modules.Organization.Data;

public sealed class LeaveRequest
{
    public Guid Id { get; set; }

    public Guid EmployeeId { get; set; }

    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    /// <summary>ChoDuyet | DaDuyet | TuChoi</summary>
    public string Status { get; set; } = "ChoDuyet";
}
