using Hrms.DemoSeeder;
using Microsoft.Data.SqlClient;

namespace Hrms.AccountSync;

public sealed record CleanupCounts(int Employees, int Users);

public static class FlowTarget
{
    public static Guid Confirm(string connectionString, string confirmedServer,
        string confirmedDatabase, Guid batch)
    {
        var cs = new SqlConnectionStringBuilder(connectionString);
        if (batch == Guid.Empty || string.IsNullOrWhiteSpace(confirmedDatabase)
            || !string.Equals(cs.DataSource, confirmedServer, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(cs.InitialCatalog, confirmedDatabase, StringComparison.OrdinalIgnoreCase)
            || new[] { "master", "model", "msdb", "tempdb" }
                .Contains(cs.InitialCatalog, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Explicit matching target confirmation required.");

        return batch;
    }
}

/// <summary>
/// Xoa dung bo du lieu demo cua mot batch (nhan vien, du an, phan cong, nghi phep,
/// ky nang, phong ban, audit va 5 tai khoan demo). Khong dung nhan vien that.
/// Chay lai nhieu lan duoc: moi lenh DELETE theo tap Id co dinh.
/// </summary>
public static class DemoCleanup
{
    public static async Task<CleanupCounts> RunAsync(string connectionString, Guid batch)
    {
        var employeeIds = Range(batch, 2, 60);
        var departmentIds = Range(batch, 1, 6);
        var skillIds = Range(batch, 3, 20);
        var projectIds = Range(batch, 4, 12);
        var requirementIds = Range(batch, 5, 36);
        var assignmentIds = Range(batch, 6, 100);
        var leaveIds = Range(batch, 7, 20);
        var userPrefix = "demo-" + batch.ToString("N")[..10] + "-";
        var demoUsers = DemoAccounts.Describe(batch);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        await Exec("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=N'hrms-account-sync',"
            + "@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;"
            + "IF @r<0 THROW 51000, 'Sync lock unavailable', 1;", connection, tx);

        // Con truoc, cha sau. Bang audit chi ton tai o schema da chay migration moi.
        await DeleteIfTable(connection, tx, "alloc", "assignment_audits", "assignment_id", assignmentIds);
        await Exec("DELETE FROM alloc.assignments WHERE id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(assignmentIds)));
        await DeleteIfTable(connection, tx, "proj", "project_audits", "project_id", projectIds);
        await Exec("DELETE FROM proj.project_requirements WHERE id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(requirementIds)));
        await Exec("DELETE FROM proj.projects WHERE id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(projectIds)));
        await DeleteIfTable(connection, tx, "ntf", "notifications", "recipient_employee_id", employeeIds);
        await DeleteIfTable(connection, tx, "org", "employee_audits", "employee_id", employeeIds);
        await Exec("DELETE FROM org.employee_skills WHERE employee_id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(employeeIds)));
        await Exec("DELETE FROM org.leave_requests WHERE id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(leaveIds)));
        await Exec("DELETE FROM org.leave_requests WHERE employee_id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(employeeIds)));
        var employees = await Exec("DELETE FROM org.employees WHERE id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(employeeIds)));
        await Exec("DELETE FROM org.skills WHERE id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(skillIds)));
        await Exec("DELETE FROM org.departments WHERE id IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(departmentIds)));

        var users = await DeleteDemoUsers(connection, tx, demoUsers, userPrefix);
        await Exec("DELETE FROM org.demo_seed_batches WHERE batch_id=@id", connection, tx, ("@id", batch));
        await tx.CommitAsync();

        return new(employees, users);
    }

    private static async Task<int> DeleteDemoUsers(SqlConnection connection, SqlTransaction tx,
        DemoAccount[] demoUsers, string userPrefix)
    {
        var removed = 0;
        foreach (var account in demoUsers)
        {
            var id = await Scalar(
                "SELECT Id FROM auth.users WHERE UserName=@name OR UserName LIKE @prefix + '%'",
                connection, tx, ("@name", account.UserName), ("@prefix", userPrefix));
            if (id is not Guid userId) continue;

            foreach (var table in new[] { "user_roles", "user_claims", "user_logins", "user_tokens" })
            {
                var exists = await Scalar(
                    "SELECT CASE WHEN OBJECT_ID(N'auth.' + @t, N'U') IS NULL THEN 0 ELSE 1 END",
                    connection, tx, ("@t", table));
                if (Convert.ToInt32(exists) == 1)
                    await Exec($"DELETE FROM auth.{table} WHERE UserId=@id", connection, tx, ("@id", userId));
            }
            removed += await Exec("DELETE FROM auth.users WHERE Id=@id", connection, tx, ("@id", userId));
        }
        return removed;
    }

    private static Guid[] Range(Guid batch, int kind, int count)
        => Enumerable.Range(0, count).Select(i => DemoSeedPlan.Id(batch, kind, i)).ToArray();

    private static string Csv(Guid[] ids) => string.Join(',', ids);

    private static async Task DeleteIfTable(SqlConnection connection, SqlTransaction tx,
        string schema, string table, string column, Guid[] ids)
    {
        var exists = await Scalar(
            "SELECT CASE WHEN OBJECT_ID(@full, N'U') IS NULL THEN 0 ELSE 1 END",
            connection, tx, ("@full", $"{schema}.{table}"));
        if (Convert.ToInt32(exists) == 0) return;

        await Exec($"DELETE FROM {schema}.{table} WHERE {column} IN (SELECT CAST(value AS uniqueidentifier) FROM STRING_SPLIT(@ids, ','))",
            connection, tx, ("@ids", Csv(ids)));
    }

    private static async Task<object?> Scalar(string sql, SqlConnection connection,
        SqlTransaction tx, params (string Name, object Value)[] parameters)
    {
        await using var cmd = new SqlCommand(sql, connection, tx);
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value);
        return await cmd.ExecuteScalarAsync();
    }

    private static async Task<int> Exec(string sql, SqlConnection connection,
        SqlTransaction tx, params (string Name, object Value)[] parameters)
    {
        await using var cmd = new SqlCommand(sql, connection, tx);
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value);
        return await cmd.ExecuteNonQueryAsync();
    }
}

