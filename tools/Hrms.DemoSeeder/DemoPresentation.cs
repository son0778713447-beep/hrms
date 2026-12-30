using System.Data;
using Hrms.Modules.Identity.Data;
using Hrms.Modules.Organization.Data;
using Hrms.Modules.Projects.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hrms.DemoSeeder;

public static class DemoPresentation
{
    // Explicit maintenance command, never called at startup or by the normal idempotent seeder.
    public static async Task<int> RefreshAsync(string connectionString, string confirmedServer, string confirmedDatabase, Guid batch)
    {
        var cs = new SqlConnectionStringBuilder(connectionString);
        if (batch == Guid.Empty || string.IsNullOrWhiteSpace(confirmedDatabase)
            || !string.Equals(cs.DataSource, confirmedServer, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(cs.InitialCatalog, confirmedDatabase, StringComparison.OrdinalIgnoreCase)
            || new[] { "master", "model", "msdb", "tempdb" }.Contains(cs.InitialCatalog, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Explicit matching target confirmation required.");
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var marker = new SqlCommand("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=N'hrms-demo-seed',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000,'Seed lock unavailable',1; SELECT anchor_date FROM org.demo_seed_batches WHERE batch_id=@id AND version=1", connection, transaction);
        marker.Parameters.AddWithValue("@id", batch);
        if (await marker.ExecuteScalarAsync() is not DateTime anchor)
            throw new InvalidOperationException("A completed supported batch is required.");
        var plan = DemoSeedPlan.Build(batch, DateOnly.FromDateTime(anchor));
        await using var org = new OrgDbContext(new DbContextOptionsBuilder<OrgDbContext>().UseSqlServer(connection).Options);
        await using var proj = new ProjDbContext(new DbContextOptionsBuilder<ProjDbContext>().UseSqlServer(connection).Options);
        await using var auth = new AuthDbContext(new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(connection).Options);
        await org.Database.UseTransactionAsync(transaction);
        await proj.Database.UseTransactionAsync(transaction);
        await auth.Database.UseTransactionAsync(transaction);
        var employeeIds = plan.Employees.Select(e => e.Id).ToArray();
        var departmentIds = plan.Departments.Select(e => e.Id).ToArray();
        var projectIds = plan.Projects.Select(e => e.Id).ToArray();
        var employees = await org.Employees.Where(e => employeeIds.Contains(e.Id)).ToDictionaryAsync(e => e.Id);
        var departments = await org.Departments.Where(e => departmentIds.Contains(e.Id)).ToDictionaryAsync(e => e.Id);
        var projects = await proj.Projects.Where(e => projectIds.Contains(e.Id)).ToDictionaryAsync(e => e.Id);
        if (employees.Count != 60 || departments.Count != 6 || projects.Count != 12)
            throw new InvalidOperationException("Batch rows are missing; no presentation changes applied.");
        string[] oldNames = ["An", "Bình", "Chi", "Dũng", "Giang", "Hà", "Khánh", "Lan", "Minh", "Nam"];
        string[] oldDepartments = ["Demo Kỹ thuật", "Demo Kiểm thử", "Demo Sản phẩm", "Demo Dữ liệu", "Demo Vận hành", "Demo Thiết kế"];
        string[] oldProjects = ["Cổng nhân sự", "Quản lý kho", "Dịch vụ khách hàng", "Báo cáo", "Ứng dụng nội bộ", "Kiểm thử"];
        var changes = 0;
        void Check(string current, string legacy, string desired)
        {
            if (current != legacy && current != desired)
                throw new InvalidOperationException("User-edited batch label found; no presentation changes applied.");
        }
        for (var i = 0; i < plan.Employees.Length; i++)
        {
            var expected = plan.Employees[i];
            var row = employees[expected.Id];
            if (row.Code != expected.Code) throw new InvalidOperationException("Batch employee code changed.");
            Check(row.FullName, $"Demo Giả Lập {oldNames[i % 10]} {i + 1:00}", expected.FullName);
            if (row.FullName != expected.FullName) { row.FullName = expected.FullName; changes++; }
        }
        for (var i = 0; i < plan.Departments.Length; i++)
        {
            var expected = plan.Departments[i];
            var row = departments[expected.Id];
            if (row.Code != expected.Code) throw new InvalidOperationException("Batch department code changed.");
            Check(row.Name, oldDepartments[i], expected.Name);
            if (row.Name != expected.Name) { row.Name = expected.Name; changes++; }
        }
        for (var i = 0; i < plan.Projects.Length; i++)
        {
            var expected = plan.Projects[i];
            var row = projects[expected.Id];
            if (row.Code != expected.Code) throw new InvalidOperationException("Batch project code changed.");
            Check(row.Name, $"Demo Giả lập {oldProjects[i % 6]} {i + 1:00}", expected.Name);
            if (row.Name != expected.Name) { row.Name = expected.Name; changes++; }
        }
        var accounts = DemoAccounts.Describe(batch);
        var accountIds = Enumerable.Range(0, accounts.Length).Select(i => DemoSeedPlan.Id(batch, 8, i)).ToArray();
        var users = await auth.Users.Where(u => accountIds.Contains(u.Id)).ToListAsync();
        foreach (var user in users)
        {
            var index = Array.IndexOf(accountIds, user.Id);
            var account = accounts[index];
            if (user.EmployeeId != account.EmployeeId || user.UserName != account.UserName)
                throw new InvalidOperationException("Batch account ownership changed.");
            var employeeIndex = Array.IndexOf(employeeIds, account.EmployeeId);
            var desired = plan.Employees[employeeIndex].FullName;
            Check(user.FullName, $"Demo Giả Lập {oldNames[employeeIndex % 10]} {employeeIndex + 1:00}", desired);
            if (user.FullName != desired) { user.FullName = desired; changes++; }
        }
        // All expected-value checks finish before the first write; any failure rolls back all contexts.
        await org.SaveChangesAsync();
        await proj.SaveChangesAsync();
        await auth.SaveChangesAsync();
        await transaction.CommitAsync();
        return changes;
    }
}
