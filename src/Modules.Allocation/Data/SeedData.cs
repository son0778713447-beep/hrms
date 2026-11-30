using Microsoft.EntityFrameworkCore;

namespace Hrms.Modules.Allocation.Data;

/// <summary>
/// Phan cong mau. Guid nhan vien khop voi seed cua module Organization,
/// Guid du an khop voi seed cua module Projects.
/// </summary>
internal static class SeedData
{
    private static readonly Guid Emp1 = Guid.Parse("22222222-2222-2222-2222-222222222201");
    private static readonly Guid Emp2 = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid Emp3 = Guid.Parse("22222222-2222-2222-2222-222222222203");

    private static readonly Guid Proj1 = Guid.Parse("55555555-5555-5555-5555-555555555501");
    private static readonly Guid Proj2 = Guid.Parse("55555555-5555-5555-5555-555555555502");

    public static void Apply(ModelBuilder b)
    {
        b.Entity<Assignment>().HasData(
            new Assignment
            {
                Id = Guid.Parse("66666666-6666-6666-6666-666666666601"),
                ProjectId = Proj1,
                EmployeeId = Emp1,
                AllocationPct = 50m,
                FromDate = new DateOnly(2026, 12, 1),
                ToDate = new DateOnly(2027, 3, 31),
                IsActive = true,
                CreatedAt = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero)
            },
            new Assignment
            {
                Id = Guid.Parse("66666666-6666-6666-6666-666666666602"),
                ProjectId = Proj1,
                EmployeeId = Emp2,
                AllocationPct = 60m,
                FromDate = new DateOnly(2026, 12, 1),
                ToDate = new DateOnly(2027, 2, 28),
                IsActive = true,
                CreatedAt = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero)
            },
            new Assignment
            {
                Id = Guid.Parse("66666666-6666-6666-6666-666666666603"),
                ProjectId = Proj2,
                EmployeeId = Emp3,
                AllocationPct = 40m,
                FromDate = new DateOnly(2026, 12, 15),
                ToDate = new DateOnly(2027, 1, 31),
                IsActive = true,
                CreatedAt = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero)
            });
    }
}
