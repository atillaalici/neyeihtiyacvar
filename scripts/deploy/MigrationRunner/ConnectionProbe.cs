using Npgsql;

internal static class ConnectionProbe
{
    public static async Task<int> RunAsync()
    {
        try
        {
            var value = Environment.GetEnvironmentVariable(
                "ConnectionStrings__DefaultConnection");

            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException();

            var config = ConnectionPolicy.Validate(value);

            await using var connection =
                new NpgsqlConnection(config.ConnectionString);

            await connection.OpenAsync();

            await using var transaction =
                await connection.BeginTransactionAsync();

            await using (var readOnly = new NpgsqlCommand(
                "SET TRANSACTION READ ONLY",
                connection, transaction))
            {
                await readOnly.ExecuteNonQueryAsync();
            }

            const string sql = """
                SELECT session_user::text,
                       current_user::text,
                       current_database(),
                       NOT (rolsuper OR rolcreatedb OR
                            rolcreaterole OR rolreplication OR
                            rolbypassrls),
                       (SELECT COUNT(*)
                        FROM public."__EFMigrationsHistory")
                FROM pg_catalog.pg_roles
                WHERE rolname = current_user
                """;

            await using var command =
                new NpgsqlCommand(sql, connection, transaction);

            long count;

            await using (var reader =
                await command.ExecuteReaderAsync())
            {
                if (!await reader.ReadAsync() ||
                    reader.GetString(0) != "neyeihtiyacvar_app" ||
                    reader.GetString(1) != "neyeihtiyacvar_app" ||
                    reader.GetString(2) != "neyeihtiyacvar" ||
                    !reader.GetBoolean(3))
                {
                    throw new InvalidOperationException();
                }

                count = reader.GetInt64(4);
            }

            await transaction.RollbackAsync();

            Console.WriteLine("DATABASE CONNECTION VERIFIED");
            Console.WriteLine("DATABASE ROLE VERIFIED");
            Console.WriteLine($"MIGRATION COUNT: {count}");
            Console.WriteLine("READ ONLY PROBE SUCCESS");

            return 0;
        }
        catch (Exception)
        {
            Console.Error.WriteLine("DATABASE PROBE FAILED");
            return 1;
        }
    }
}
