using System.Data.Common;
using Hrms.Modules.Allocation.Data;
using Hrms.Modules.Allocation.Services;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Hrms.Sql.IntegrationTests;

public sealed class AllocationConcurrencyTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Assignment_waits_for_project_management_lock_before_validating_or_writing()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        var options = new DbContextOptionsBuilder<AllocDbContext>().UseSqlServer(database.ConnectionString).Options;
        await using var holder = new AllocDbContext(options);
        await holder.Database.MigrateAsync();
        var project = Guid.NewGuid();
        var employee = Guid.NewGuid();
        await using var transaction = await holder.Database.BeginTransactionAsync();
        var resource = $"hrms:allocation:project:{project:D}";
        await holder.Database.ExecuteSqlInterpolatedAsync($"""
            EXEC sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction';
            """);
        await using var writer = new AllocDbContext(options);
        var lookup = new Lookups(employee);
        var service = new AssignmentService(writer, lookup, lookup, lookup, lookup, NullLogger<AssignmentService>.Instance);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var error = await Record.ExceptionAsync(() => service.CreateAsync(
            new(project, employee, 40, new(2027, 1, 1), new(2027, 1, 31)), Guid.NewGuid(), cancellation.Token));
        // SqlClient may surface cancellation of sp_getapplock as SqlException rather than OCE.
        Assert.True(cancellation.IsCancellationRequested);
        Assert.True(error is OperationCanceledException or Microsoft.Data.SqlClient.SqlException);
        Assert.False(await holder.Assignments.AnyAsync(a => a.EmployeeId == employee));
    }

    [Fact]
    public async Task Audit_insert_failure_rolls_back_assignment_write()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        await using var db = new AllocDbContext(new DbContextOptionsBuilder<AllocDbContext>()
            .UseSqlServer(database.ConnectionString).Options);
        await db.Database.MigrateAsync();
        var count = await db.Assignments.CountAsync();
        var auditCount = await db.AssignmentAudits.CountAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER [alloc].[test_reject_audit] ON [alloc].[assignment_audits]
            AFTER INSERT AS THROW 51002, 'Test audit write failure', 1;
            """);
        var lookup = new Lookups(Guid.NewGuid());
        var svc = new AssignmentService(db, lookup, lookup, lookup, lookup, NullLogger<AssignmentService>.Instance);
        await Assert.ThrowsAsync<DbUpdateException>(() => svc.CreateAsync(
            new(Guid.NewGuid(), Guid.NewGuid(), 40m, new(2027, 1, 1), new(2027, 1, 31)), Guid.NewGuid()));
        db.ChangeTracker.Clear();
        Assert.Equal(count, await db.Assignments.CountAsync());
        Assert.Equal(auditCount, await db.AssignmentAudits.CountAsync());
    }

    [Fact]
    public async Task Database_rejects_non_multiple_of_five()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        await using var db = new AllocDbContext(new DbContextOptionsBuilder<AllocDbContext>()
            .UseSqlServer(database.ConnectionString).Options);
        await db.Database.MigrateAsync();
        db.Assignments.Add(new Assignment { Id = Guid.NewGuid(), EmployeeId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(), AllocationPct = 7m, FromDate = new(2027, 1, 1), ToDate = new(2027, 1, 31) });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Two_simultaneous_40_percent_creates_over_existing_40_only_one_succeeds()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        var options = new DbContextOptionsBuilder<AllocDbContext>()
            .UseSqlServer(database.ConnectionString).Options;
        var emp = Guid.NewGuid();
        await using (var setup = new AllocDbContext(options))
        {
            await setup.Database.MigrateAsync();
            setup.Assignments.Add(new Assignment { Id = Guid.NewGuid(), EmployeeId = emp,
                ProjectId = Guid.NewGuid(), AllocationPct = 40m,
                FromDate = new(2027, 1, 1), ToDate = new(2027, 1, 31) });
            await setup.SaveChangesAsync();
        }
        var delayed = new DbContextOptionsBuilder<AllocDbContext>()
            .UseSqlServer(database.ConnectionString).AddInterceptors(new DelayWorkloadRead()).Options;
        await using var db1 = new AllocDbContext(delayed);
        await using var db2 = new AllocDbContext(delayed);
        var lookup = new Lookups(emp);
        AssignmentService Service(AllocDbContext db) => new(db, lookup, lookup, lookup,
            lookup, NullLogger<AssignmentService>.Instance);
        CreateAssignmentRequest Request() => new(Guid.NewGuid(), emp, 40m, new(2027, 1, 1), new(2027, 1, 31));
        var results = await Task.WhenAll(Service(db1).CreateAsync(Request(), Guid.NewGuid()),
            Service(db2).CreateAsync(Request(), Guid.NewGuid()));
        Assert.Single(results, r => r.Error is null);
        Assert.Equal("ALLOC_OVERLOAD", Assert.Single(results, r => r.Error is not null).Error!.Code);
        await using var verify = new AllocDbContext(options);
        Assert.Equal(80m, await verify.Assignments.Where(a => a.EmployeeId == emp && a.IsActive).SumAsync(a => a.AllocationPct));
        Assert.Single(await verify.AssignmentAudits.Where(a => a.Action == "Created").ToListAsync());
    }

    // Widen the race at the real SQL read, without a barrier that would deadlock correctly locked code.
    private sealed class DelayWorkloadRead : DbCommandInterceptor
    {
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command,
            CommandExecutedEventData eventData, DbDataReader result, CancellationToken ct = default)
        {
            if (command.CommandText.StartsWith("SELECT", StringComparison.Ordinal) &&
                command.CommandText.Contains("[alloc].[assignments]", StringComparison.Ordinal))
                await Task.Delay(300, ct);
            return result;
        }
    }

    private sealed class Lookups(Guid employee) : IEmployeeLookup, IProjectLookup, ILeaveLookup, INotificationWriter
    {
        Task<EmployeeSnapshot?> IEmployeeLookup.GetAsync(Guid id, CancellationToken ct)
            => Task.FromResult<EmployeeSnapshot?>(new(employee, "DEMO", "Demo", Guid.Empty, "Demo", "Dev", true, new(2020, 1, 1)));
        Task<ProjectSnapshot?> IProjectLookup.GetAsync(Guid id, CancellationToken ct)
            => Task.FromResult<ProjectSnapshot?>(new(id, "DEMO", "Demo", ProjectStatus.DangChay, new(2027, 1, 1), new(2027, 12, 31), Guid.Empty, null, true));
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>> GetApprovedLeaveDaysAsync(
            IReadOnlyCollection<Guid> ids, DateOnly from, DateOnly to, CancellationToken ct)
            => Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DateOnly>>>(new Dictionary<Guid, IReadOnlyList<DateOnly>>());
        public Task WriteAsync(Guid id, string title, string body, string? link, CancellationToken ct) => Task.CompletedTask;
        Task<IReadOnlyList<EmployeeSnapshot>> IEmployeeLookup.GetActiveAsync(CancellationToken ct) => throw new NotSupportedException();
        Task<IReadOnlyList<ProjectSnapshot>> IProjectLookup.GetActiveAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<EmployeeSnapshot>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<ProjectSnapshot>> GetByManagerAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }
}
