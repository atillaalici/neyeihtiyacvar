using Npgsql;

internal static class ConnectionPolicyTests
{
    public static int Run()
    {
        int passed = 0;

        var valid = new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1",
            Port = 5432,
            Database = "neyeihtiyacvar",
            Username = "neyeihtiyacvar_app",
            Password = "test;password=\"special\""
        };

        void Check(string name, bool result)
        {
            if (!result)
                throw new Exception($"FAIL: {name}");

            passed++;
            Console.WriteLine($"PASS: {name}");
        }

        void Reject(string name,
                    Action<NpgsqlConnectionStringBuilder> change)
        {
            var input = new NpgsqlConnectionStringBuilder(
                valid.ConnectionString);

            change(input);

            bool rejected = false;

            try
            {
                ConnectionPolicy.Validate(input.ConnectionString);
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }

            Check(name, rejected);
        }

        var result = ConnectionPolicy.Validate(valid.ConnectionString);

        Check("Valid connection", result.Database == valid.Database);
        Check("Special password preserved", result.Password == valid.Password);
        Check("Pooling disabled", !result.Pooling);
        Check("Security info disabled", !result.PersistSecurityInfo);
        Check("Error details disabled", !result.IncludeErrorDetail);
        Check("Connection timeout", result.Timeout == 10);
        Check("Command timeout", result.CommandTimeout == 600);

        Reject("External host rejected", x => x.Host = "example.com");
        Reject("Multiple hosts rejected", x => x.Host = "localhost,example.com");
        Reject("Wrong port rejected", x => x.Port = 5433);
        Reject("Wrong database rejected", x => x.Database = "postgres");
        Reject("Superuser rejected", x => x.Username = "postgres");
        Reject("Empty password rejected", x => x.Password = "");

        var extra = new NpgsqlConnectionStringBuilder(valid.ConnectionString)
        {
            SearchPath = "untrusted",
            Pooling = true,
            IncludeErrorDetail = true
        };

        var sanitized = ConnectionPolicy.Validate(extra.ConnectionString);

        Check("Search path removed", string.IsNullOrEmpty(sanitized.SearchPath));
        Check("Unsafe pooling overridden", !sanitized.Pooling);
        Check("Unsafe error details overridden", !sanitized.IncludeErrorDetail);

        Console.WriteLine($"CONNECTION POLICY TESTS: {passed}/16 PASSED");

        return passed == 16 ? 0 : 1;
    }
}
