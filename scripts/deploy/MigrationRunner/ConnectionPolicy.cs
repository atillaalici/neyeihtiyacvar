using Npgsql;

internal static class ConnectionPolicy
{
    public static NpgsqlConnectionStringBuilder Validate(string value)
    {
        var source = new NpgsqlConnectionStringBuilder(value);

        if (source.Host is not ("localhost" or "127.0.0.1" or "::1"))
            throw new InvalidOperationException("Invalid database host.");

        if (source.Port != 5432)
            throw new InvalidOperationException("Invalid database port.");

        if (source.Database != "neyeihtiyacvar")
            throw new InvalidOperationException("Invalid database name.");

        if (source.Username != "neyeihtiyacvar_app")
            throw new InvalidOperationException("Invalid database user.");

        if (string.IsNullOrEmpty(source.Password))
            throw new InvalidOperationException("Database password missing.");

        return new NpgsqlConnectionStringBuilder
        {
            Host = source.Host,
            Port = source.Port,
            Database = source.Database,
            Username = source.Username,
            Password = source.Password,
            Pooling = false,
            Timeout = 10,
            CommandTimeout = 600,
            PersistSecurityInfo = false,
            IncludeErrorDetail = false,
            ApplicationName = "NeyeIhtiyacVar.MigrationRunner"
        };
    }
}
