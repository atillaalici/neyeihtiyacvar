using Npgsql;


if (args.Length == 3 && args[0] == "--commit")
{
    Environment.ExitCode = 10;

    try
    {
        if (args[1] != "--approved")
            return;

        var value = Environment.GetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(value))
            return;

        var config = ConnectionPolicy.Validate(value);
        var file = new FileInfo(args[2]);

        if (!file.Exists || file.Length > 1024 * 1024)
            return;

        var expected = await File.ReadAllLinesAsync(file.FullName);

        if (expected.Length == 0 || expected.Length > 10000 ||
            expected.Any(x =>
                !System.Text.RegularExpressions.Regex.IsMatch(
                    x, @"^[0-9]{14}_[A-Za-z0-9_]+$")))
            return;

        const int limit = 34 * 1024 * 1024;
        var buffer = new char[8192];
        var sql = new System.Text.StringBuilder();
        int count;

        while ((count = await Console.In.ReadAsync(
            buffer.AsMemory())) > 0)
        {
            if (sql.Length + count > limit)
                return;

            sql.Append(buffer, 0, count);
        }

        Environment.ExitCode = 20;

        var result = await MigrationCommitExecutor.ExecuteAsync(
            sql.ToString(), config.ConnectionString, expected, true);

        Environment.ExitCode = (int)result;
        Console.WriteLine(result.ToString());
    }
    catch (Exception)
    {
        Console.Error.WriteLine("MIGRATION EXECUTION FAILED");
    }

    return;
}

#if MIGRATION_TEST
if (args.Length == 3 && args[0] == "--commit-test")
{
    try
    {
        var value = Environment.GetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException();

        var config = ConnectionPolicy.Validate(value);

        if (config.Password != "ci_runner_app_only")
            throw new InvalidOperationException();

        if (args[1] is not ("--approved" or "--not-approved"))
            throw new InvalidOperationException();

        var approved = args[1] == "--approved";

        if (!approved)
        {
            Console.WriteLine("RejectedBeforeExecution");
            Environment.ExitCode = 10;
            return;
        }

        var expectedFile = new FileInfo(args[2]);

        if (!expectedFile.Exists ||
            expectedFile.Length > 1024 * 1024)
            throw new InvalidOperationException();

        var expected = await File.ReadAllLinesAsync(
            expectedFile.FullName);

        if (expected.Length == 0 ||
            expected.Length > 10000 ||
            expected.Any(x =>
                !System.Text.RegularExpressions.Regex.IsMatch(
                    x, @"^[0-9]{14}_[A-Za-z0-9_]+$")))
            throw new InvalidOperationException();

        const int limit = 34 * 1024 * 1024;

        var buffer = new char[8192];
        var sql = new System.Text.StringBuilder();

        int count;

        while ((count = await Console.In.ReadAsync(
            buffer.AsMemory())) > 0)
        {
            if (sql.Length + count > limit)
                throw new InvalidOperationException();

            sql.Append(buffer, 0, count);
        }

        var result = await MigrationCommitExecutor.ExecuteAsync(
            sql.ToString(),
            config.ConnectionString,
            expected,
            approved);

        Console.WriteLine(result.ToString());
        Environment.ExitCode = (int)result;
    }
    catch (Exception)
    {
        Console.Error.WriteLine("COMMIT TEST REJECTED");
        Environment.ExitCode = 10;
    }

    return;
}

if (args.Length == 1 && args[0] == "--verify-history-test")
{
    try
    {
        var value = Environment.GetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException();

        var config = ConnectionPolicy.Validate(value);

        if (config.Password != "ci_runner_app_only")
            throw new InvalidOperationException();

        var expected = new List<string>();

        string? line;

        while ((line = await Console.In.ReadLineAsync()) != null)
        {
            if (expected.Count >= 10000 || line.Length > 150)
                throw new InvalidOperationException();

            expected.Add(line);
        }

        var valid = await MigrationHistoryVerifier.VerifyAsync(
            config.ConnectionString, expected);

        Console.WriteLine(valid
            ? "MIGRATION HISTORY VERIFIED"
            : "MIGRATION HISTORY MISMATCH");

        Environment.ExitCode = valid ? 0 : 2;
    }
    catch (Exception)
    {
        Console.Error.WriteLine("MIGRATION VERIFICATION FAILED");
        Environment.ExitCode = 1;
    }

    return;
}

if (args.Length == 1 && args[0] == "--rollback-test")
{
    try
    {
        var value = Environment.GetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException();

        var config = ConnectionPolicy.Validate(value);

        if (config.Password != "ci_runner_app_only")
            throw new InvalidOperationException();

        const int limit = 34 * 1024 * 1024;

        var buffer = new char[8192];
        var sql = new System.Text.StringBuilder();

        int count;

        while ((count = await Console.In.ReadAsync(
            buffer.AsMemory())) > 0)
        {
            if (sql.Length + count > limit)
                throw new InvalidOperationException();

            sql.Append(buffer, 0, count);
        }

        Environment.ExitCode =
            await SqlExecutor.RollbackTestAsync(
                sql.ToString(), config.ConnectionString);
    }
    catch (Exception)
    {
        Console.Error.WriteLine("ROLLBACK TEST REJECTED");
        Environment.ExitCode = 1;
    }

    return;
}

#endif

if (args.Length == 1 && args[0] == "--check-connection")
{
    Environment.ExitCode = await ConnectionProbe.RunAsync();
    return;
}

if (args.Length == 1 && args[0] == "--self-test")
{
    Environment.ExitCode = ConnectionPolicyTests.Run();
    return;
}


if (args.Length == 1 && args[0] == "--validate-config")
{
    try
    {
        var value = Environment.GetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException(
                "Connection configuration missing.");

        ConnectionPolicy.Validate(value);

        Console.WriteLine("CONNECTION CONFIGURATION VALID");
        Environment.ExitCode = 0;
    }
    catch (Exception)
    {
        Console.Error.WriteLine(
            "CONNECTION CONFIGURATION REJECTED");
        Environment.ExitCode = 1;
    }

    return;
}

Console.WriteLine("Neye Ihtiyac Var - MigrationRunner");
Console.WriteLine($"Npgsql: {typeof(NpgsqlConnection).Assembly.GetName().Version}");
Console.Error.WriteLine("Unsupported command.");
Environment.ExitCode = 10;
