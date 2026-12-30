using Hrms.Modules.Allocation.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Data.SqlClient;
using Xunit.Abstractions;

namespace Hrms.Sql.IntegrationTests;

public sealed class AllocationMigrationTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Legacy_override_is_preserved_as_explicitly_imported_snapshot()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        await using var db = new AllocDbContext(new DbContextOptionsBuilder<AllocDbContext>()
            .UseSqlServer(database.ConnectionString).Options);
        await db.GetService<IMigrator>().MigrateAsync("20261207005538_AddOverrideBy");
        var id = await db.Assignments.Select(a => a.Id).FirstAsync();
        var actor = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE [alloc].[assignments] SET [override_note]=N'Legacy acknowledged reason',
                [override_by]={actor}, [override_at]=SYSUTCDATETIME() WHERE [id]={id}
            """);
        await db.Database.MigrateAsync();
        var imported = await db.AssignmentAudits.SingleAsync(a => a.AssignmentId == id);
        Assert.Equal("ImportedLegacy", imported.Action);
        Assert.Equal(Guid.Empty, imported.ActorId);
        Assert.Contains("not reconstructed", imported.Reason);
        Assert.Contains("Legacy acknowledged reason", imported.AfterJson);
        Assert.Equal("Legacy acknowledged reason", (await db.Assignments.SingleAsync(a => a.Id == id)).OverrideNote);
    }

    [Fact]
    public async Task Incompatible_existing_percent_aborts_migration_without_changing_row()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        await using var db = new AllocDbContext(new DbContextOptionsBuilder<AllocDbContext>()
            .UseSqlServer(database.ConnectionString).Options);
        await db.GetService<IMigrator>().MigrateAsync("20261207005538_AddOverrideBy");
        var id = await db.Assignments.Select(a => a.Id).FirstAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE [alloc].[assignments] SET [allocation_pct]=7 WHERE [id]={id}");
        var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.MigrateAsync());
        Assert.Equal(51001, error.Number);
        Assert.Equal(7m, await db.Assignments.Where(a => a.Id == id).Select(a => a.AllocationPct).SingleAsync());
        Assert.DoesNotContain("20261222185627_AddAssignmentAudit", await db.Database.GetAppliedMigrationsAsync());
    }
}
