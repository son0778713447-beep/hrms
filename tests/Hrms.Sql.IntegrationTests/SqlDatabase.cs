using Microsoft.Data.SqlClient;
using Xunit.Abstractions;

namespace Hrms.Sql.IntegrationTests;

/// <summary>Owns only one generated local test database, never an existing database.</summary>
internal sealed class SqlDatabase : IAsyncDisposable
{
    private readonly string name = "Hrms_Test_" + Guid.NewGuid().ToString("N");
    private readonly SqlConnectionStringBuilder master;
    private readonly ITestOutputHelper output;
    public string ConnectionString { get; private set; } = "";

    public SqlDatabase(ITestOutputHelper output)
    {
        this.output = output;
        master = new(Environment.GetEnvironmentVariable("HRMS_TEST_SQL")
            ?? "Server=localhost;Integrated Security=true;TrustServerCertificate=true");
        if (master.DataSource is not ("localhost" or "." or "127.0.0.1" or "localhost,1433"))
            throw new InvalidOperationException("Integration tests require a local SQL Server.");
        master.InitialCatalog = "master";
    }

    public async Task CreateAsync()
    {
        var dir = Environment.GetEnvironmentVariable("HRMS_TEST_DATA_DIR");
        var files = "";
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
            var data = Path.Combine(dir, name + ".mdf").Replace("'", "''");
            var log = Path.Combine(dir, name + ".ldf").Replace("'", "''");
            files = $" ON PRIMARY (NAME=N'{name}', FILENAME=N'{data}') LOG ON (NAME=N'{name}_log', FILENAME=N'{log}')";
        }
        await ExecuteMasterAsync($"CREATE DATABASE [{name}]{files}");
        ConnectionString = new SqlConnectionStringBuilder(master.ConnectionString) { InitialCatalog = name }.ConnectionString;
        output.WriteLine($"Created isolated SQL database {name}; files={dir ?? "SQL default directory"}");
    }

    private async Task ExecuteMasterAsync(string sql)
    {
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using var cmd = new SqlCommand(sql, connection);
        await cmd.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (string.IsNullOrEmpty(ConnectionString)) return;
        if (!name.StartsWith("Hrms_Test_", StringComparison.Ordinal))
            throw new InvalidOperationException("Refusing cleanup outside owned test database.");
        SqlConnection.ClearAllPools();
        await ExecuteMasterAsync($"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]");
        output.WriteLine($"Dropped owned SQL database {name}");
    }
}
