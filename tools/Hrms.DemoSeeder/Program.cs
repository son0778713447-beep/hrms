using System.Globalization;
using Hrms.DemoSeeder;

// No connection strings or passwords accepted in command-line arguments/history.
if (args.Length != 7 || args[1] != "--server" || args[3] != "--database" || args[5] != "--batch"
    || args[0] is not ("data" or "accounts" or "refresh-presentation") || !Guid.TryParse(args[6], out var batch))
{
    Console.Error.WriteLine("Usage: data|accounts|refresh-presentation --server <confirmed-server> --database <confirmed-db> --batch <guid>. Set HRMS_SEED_CONNECTION externally; accounts also requires HRMS_DEMO_ADMIN_PASSWORD, HRMS_DEMO_PM_PASSWORD, HRMS_DEMO_EMP_PASSWORD.");
    return 2;
}
try
{
    var connection = Environment.GetEnvironmentVariable("HRMS_SEED_CONNECTION")
        ?? throw new InvalidOperationException("Missing external connection configuration.");
    if (args[0] == "data")
    {
        var dateText = Environment.GetEnvironmentVariable("HRMS_SEED_ANCHOR");
        var date = dateText is null ? DateOnly.FromDateTime(DateTime.UtcNow) : DateOnly.ParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var result = await DemoSeedRunner.SeedAsync(connection, args[2], args[4], batch, date);
        Console.WriteLine($"Batch {batch:D}: {(result.AlreadyApplied ? "already applied, unchanged" : "created")}; anchor={result.Anchor:yyyy-MM-dd}; allocated data={result.DataMb:F2} MB; log={result.LogMb:F2} MB.");
    }
    else if (args[0] == "refresh-presentation")
    {
        var changed = await DemoPresentation.RefreshAsync(connection, args[2], args[4], batch);
        Console.WriteLine($"Batch presentation refreshed: {changed} labels changed. IDs, accounts, passwords and assignments preserved.");
    }
    else
    {
        await DemoAccounts.CreateAsync(connection, args[2], args[4], batch,
            Environment.GetEnvironmentVariable("HRMS_DEMO_ADMIN_PASSWORD") ?? "",
            Environment.GetEnvironmentVariable("HRMS_DEMO_PM_PASSWORD") ?? "",
            Environment.GetEnvironmentVariable("HRMS_DEMO_EMP_PASSWORD") ?? "");
        Console.WriteLine("Accounts provisioned or verified without password changes. Usernames:");
        foreach (var account in DemoAccounts.Describe(batch)) Console.WriteLine($"{account.Role}: {account.UserName}");
    }
    return 0;
}
catch (Exception error)
{
    // SQL/connection/provider errors can contain secrets: never echo exception messages.
    Console.Error.WriteLine($"Seed stopped ({error.GetType().Name}). No credentials logged. Check target confirmation, schema, data rules, capacity, collision and password policy; no automatic repair performed.");
    return 1;
}
