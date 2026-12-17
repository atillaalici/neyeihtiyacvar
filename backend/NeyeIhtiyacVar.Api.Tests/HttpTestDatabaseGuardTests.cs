namespace NeyeIhtiyacVar.Api.Tests;

public sealed class HttpTestDatabaseGuardTests
{
    [Theory]
    [InlineData(5433)]
    [InlineData(5437)]
    public void Allows_isolated_http_test_database(int port)
    {
        var connection =
            $"Host=127.0.0.1;Port={port};Database=neyeihtiyacvar_http_test;Username=neyeihtiyacvar;Password=test";

        HttpTestDatabaseGuard.Validate(connection);
    }

    [Theory]
    [InlineData("neyeihtiyacvar")]
    [InlineData("neyeihtiyacvar_windows_test")]
    [InlineData("postgres")]
    public void Rejects_other_databases(string database)
    {
        foreach (var port in new[] { 5433, 5437 })
        {
            var connection =
                $"Host=127.0.0.1;Port={port};Database={database};Username=neyeihtiyacvar;Password=test";

            Assert.Throws<InvalidOperationException>(
                () => HttpTestDatabaseGuard.Validate(connection));
        }
    }

    [Theory]
    [InlineData("127.0.0.1", 5432, "neyeihtiyacvar")]
    [InlineData("127.0.0.1", 5434, "neyeihtiyacvar")]
    [InlineData("127.0.0.1", 5435, "neyeihtiyacvar")]
    [InlineData("127.0.0.1", 5436, "neyeihtiyacvar")]
    [InlineData("192.0.2.1", 5437, "neyeihtiyacvar")]
    [InlineData("127.0.0.1", 5437, "postgres")]
    public void Rejects_unsafe_connections(
        string host, int port, string username)
    {
        var connection =
            $"Host={host};Port={port};Database=neyeihtiyacvar_http_test;Username={username};Password=test";

        Assert.Throws<InvalidOperationException>(
            () => HttpTestDatabaseGuard.Validate(connection));
    }
}
