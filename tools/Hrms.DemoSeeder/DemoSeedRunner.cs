using System.Data;
using System.Text.Json;
using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Identity.Data;
using Hrms.Modules.Notifications.Data;
using Hrms.Modules.Organization.Data;
using Hrms.Modules.Projects.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hrms.DemoSeeder;

/// <summary>Privileged, explicit bootstrap composition; never registered in the API host.</summary>
public static class DemoSeedRunner
{
    public static async Task<SeedResult> SeedAsync(string connectionString, string confirmedServer,
        string confirmedDatabase, Guid batchId, DateOnly date)
    {
        var cs = new SqlConnectionStringBuilder(connectionString);
        if (batchId == Guid.Empty || string.IsNullOrWhiteSpace(confirmedDatabase)
            || !string.Equals(cs.DataSource, confirmedServer, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(cs.InitialCatalog, confirmedDatabase, StringComparison.OrdinalIgnoreCase)
            || new[] { "master", "model", "msdb", "tempdb" }.Contains(cs.InitialCatalog, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Explicit matching server/database and nonempty batch confirmation required.");
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var org = new OrgDbContext(new DbContextOptionsBuilder<OrgDbContext>().UseSqlServer(connection, x => x.MigrationsHistoryTable("__ef_migrations", "org")).Options);
        await using var proj = new ProjDbContext(new DbContextOptionsBuilder<ProjDbContext>().UseSqlServer(connection, x => x.MigrationsHistoryTable("__ef_migrations", "proj")).Options);
        await using var alloc = new AllocDbContext(new DbContextOptionsBuilder<AllocDbContext>().UseSqlServer(connection, x => x.MigrationsHistoryTable("__ef_migrations", "alloc")).Options);
        await using var auth = new AuthDbContext(new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(connection, x => x.MigrationsHistoryTable("__ef_migrations", "auth")).Options);
        await using var ntf = new NtfDbContext(new DbContextOptionsBuilder<NtfDbContext>().UseSqlServer(connection, x => x.MigrationsHistoryTable("__ef_migrations", "ntf")).Options);
        foreach (var db in new DbContext[] { org, proj, alloc, auth, ntf })
        {
            await db.Database.UseTransactionAsync(transaction);
            if ((await db.Database.GetPendingMigrationsAsync()).Any()) throw new InvalidOperationException("Pending migrations: apply reviewed additive migrations before seeding.");
        }
        async Task<object?> Scalar(string sql, params SqlParameter[] parameters)
        {
            await using var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = 60 };
            command.Parameters.AddRange(parameters);
            return await command.ExecuteScalarAsync();
        }
        await Scalar("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=N'hrms-demo-seed', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Seed lock unavailable', 1;");
        // Preflight is read-only up to this point. Never repair existing invalid rows.
        var invalid = Convert.ToInt32(await Scalar("""
            SELECT CASE WHEN
              EXISTS(SELECT 1 FROM alloc.assignments WHERE allocation_pct<5 OR allocation_pct>100 OR allocation_pct%5<>0 OR from_date>=to_date)
              OR EXISTS(SELECT 1 FROM org.employees e LEFT JOIN org.departments d ON d.id=e.department_id WHERE d.id IS NULL)
              OR EXISTS(SELECT 1 FROM alloc.assignments a LEFT JOIN org.employees e ON e.id=a.employee_id LEFT JOIN proj.projects p ON p.id=a.project_id
                WHERE e.id IS NULL OR p.id IS NULL OR (a.is_active=1 AND (a.from_date<p.start_date OR a.to_date>p.end_date OR (a.to_date>=@today AND (e.is_active=0 OR p.is_active=0 OR p.status<>'DangChay')))))
              OR EXISTS(SELECT 1 FROM alloc.assignments a JOIN alloc.assignments b ON a.employee_id=b.employee_id AND a.project_id=b.project_id AND a.id<>b.id AND a.from_date<=b.to_date AND b.from_date<=a.to_date WHERE a.is_active=1 AND b.is_active=1)
              OR EXISTS(SELECT 1 FROM (SELECT employee_id,from_date AS d FROM alloc.assignments WHERE is_active=1) days
                CROSS APPLY(SELECT SUM(a.allocation_pct) AS total FROM alloc.assignments a WHERE a.is_active=1 AND a.employee_id=days.employee_id AND days.d BETWEEN a.from_date AND a.to_date) load WHERE load.total>100)
            THEN 1 ELSE 0 END
            """, new SqlParameter("@today", DateTime.UtcNow.Date)));
        if (invalid != 0) throw new InvalidOperationException("Existing data violates allocation/reference rules; no seed writes applied.");
        var dataMb = Convert.ToDecimal(await Scalar("SELECT SUM(size)*8.0/1024 FROM sys.database_files WHERE type=0"));
        var logMb = Convert.ToDecimal(await Scalar("SELECT SUM(size)*8.0/1024 FROM sys.database_files WHERE type=1"));
        var usedMb = Convert.ToDecimal(await Scalar("SELECT SUM(FILEPROPERTY(name,'SpaceUsed'))*8.0/1024 FROM sys.database_files WHERE type=0"));
        if (dataMb > 30 || usedMb + 5 > 30) throw new InvalidOperationException("Insufficient 30 MB demo database budget (5 MB safety reserve).");
        await Scalar("""
            IF OBJECT_ID(N'org.demo_seed_batches',N'U') IS NULL
              CREATE TABLE org.demo_seed_batches(batch_id uniqueidentifier NOT NULL PRIMARY KEY, anchor_date date NOT NULL, version int NOT NULL, completed_at datetimeoffset NOT NULL);
            """);
        var existing = await Scalar("SELECT anchor_date FROM org.demo_seed_batches WHERE batch_id=@id", new SqlParameter("@id", batchId));
        if (existing is DateTime stored)
        {
            var version = Convert.ToInt32(await Scalar("SELECT version FROM org.demo_seed_batches WHERE batch_id=@id", new SqlParameter("@id", batchId)));
            if (version != 1) throw new InvalidOperationException("Unsupported existing seed batch version.");
            await transaction.CommitAsync();
            return new(true, DateOnly.FromDateTime(stored), dataMb, logMb);
        }
        var plan = DemoSeedPlan.Build(batchId, date);
        // Any deterministic ID/code collision is a preflight failure, not permission to overwrite.
        var employeeIds = plan.Employees.Select(x => x.Id).ToArray();
        var employeeCodes = plan.Employees.Select(x => x.Code).ToArray();
        var departmentIds = plan.Departments.Select(x => x.Id).ToArray();
        var departmentCodes = plan.Departments.Select(x => x.Code).ToArray();
        var skillIds = plan.Skills.Select(x => x.Id).ToArray();
        var skillNames = plan.Skills.Select(x => x.Name).ToArray();
        var projectIds = plan.Projects.Select(x => x.Id).ToArray();
        var projectCodes = plan.Projects.Select(x => x.Code).ToArray();
        var assignmentIds = plan.Assignments.Select(x => x.Id).ToArray();
        var leaveIds = plan.Leaves.Select(x => x.Id).ToArray();
        var requirementIds = plan.Requirements.Select(x => x.Id).ToArray();
        if (await org.Employees.AnyAsync(x => employeeIds.Contains(x.Id) || employeeCodes.Contains(x.Code))
            || await org.Departments.AnyAsync(x => departmentIds.Contains(x.Id) || departmentCodes.Contains(x.Code))
            || await org.Skills.AnyAsync(x => skillIds.Contains(x.Id) || skillNames.Contains(x.Name))
            || await proj.Projects.AnyAsync(x => projectIds.Contains(x.Id) || projectCodes.Contains(x.Code))
            || await proj.Requirements.AnyAsync(x => requirementIds.Contains(x.Id))
            || await alloc.Assignments.AnyAsync(x => assignmentIds.Contains(x.Id))
            || await org.LeaveRequests.AnyAsync(x => leaveIds.Contains(x.Id)))
            throw new InvalidOperationException("Seed identifier collision; no existing rows may be adopted or overwritten.");
        org.Departments.AddRange(plan.Departments);
        org.Skills.AddRange(plan.Skills);
        org.Employees.AddRange(plan.Employees);
        org.EmployeeSkills.AddRange(plan.EmployeeSkills);
        org.LeaveRequests.AddRange(plan.Leaves);
        await org.SaveChangesAsync();
        proj.Projects.AddRange(plan.Projects);
        proj.Requirements.AddRange(plan.Requirements);
        await proj.SaveChangesAsync();
        alloc.Assignments.AddRange(plan.Assignments);
        alloc.AssignmentAudits.AddRange(plan.Assignments.Select(a => new AssignmentAudit {
            AssignmentId = a.Id, Action = "SeedCreated", ActorId = Guid.Empty,
            AfterJson = JsonSerializer.Serialize(a), Reason = $"System seed batch {batchId:D}",
        }));
        await alloc.SaveChangesAsync();
        await Scalar("INSERT org.demo_seed_batches(batch_id,anchor_date,version,completed_at) VALUES(@id,@anchor,1,SYSUTCDATETIME())",
            new SqlParameter("@id", batchId), new SqlParameter("@anchor", plan.Anchor.ToDateTime(TimeOnly.MinValue)));
        dataMb = Convert.ToDecimal(await Scalar("SELECT SUM(size)*8.0/1024 FROM sys.database_files WHERE type=0"));
        logMb = Convert.ToDecimal(await Scalar("SELECT SUM(size)*8.0/1024 FROM sys.database_files WHERE type=1"));
        if (dataMb > 30) throw new InvalidOperationException("Database allocation exceeds demo budget; seed transaction rolled back.");
        await transaction.CommitAsync();
        return new(false, plan.Anchor, dataMb, logMb);
    }
}
