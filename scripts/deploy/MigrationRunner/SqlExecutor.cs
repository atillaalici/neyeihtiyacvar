using Npgsql;

internal static class SqlExecutor
{
    public static async Task<int> RollbackTestAsync(
        string sql, string connectionString)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sql) ||
                sql.Length > 34 * 1024 * 1024)
                throw new InvalidOperationException();

            var config = ConnectionPolicy.Validate(connectionString);

            await using var connection =
                new NpgsqlConnection(config.ConnectionString);

            await connection.OpenAsync();

            await using var transaction =
                await connection.BeginTransactionAsync();

            const string identitySql = """
                SELECT session_user = 'neyeihtiyacvar_app'
                   AND current_user = 'neyeihtiyacvar_app'
                   AND current_database() = 'neyeihtiyacvar'
                   AND NOT (rolsuper OR rolcreatedb OR
                            rolcreaterole OR rolreplication OR
                            rolbypassrls)
                FROM pg_catalog.pg_roles
                WHERE rolname = current_user
                """;

            await using (var identity = new NpgsqlCommand(
                identitySql, connection, transaction))
            {
                if (await identity.ExecuteScalarAsync() is not true)
                    throw new InvalidOperationException();
            }

            await using (var command = new NpgsqlCommand(
                sql, connection, transaction))
            {
                command.CommandTimeout = 600;
                await command.ExecuteNonQueryAsync();
            }

            await transaction.RollbackAsync();

            Console.WriteLine("SQL EXECUTION SUCCESS");
            Console.WriteLine("TRANSACTION ROLLBACK SUCCESS");

            return 0;
        }
        catch (Exception)
        {
            Console.Error.WriteLine("SQL EXECUTION FAILED");
            return 1;
        }
    }
}
