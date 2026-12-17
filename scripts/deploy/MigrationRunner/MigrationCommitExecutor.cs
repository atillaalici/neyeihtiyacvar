using Npgsql;

internal static class MigrationCommitExecutor
{
    public static async Task<MigrationExecutionResult> ExecuteAsync(
        string sql,
        string connectionString,
        IReadOnlyList<string> expected,
        bool approved)
    {
        if (!approved ||
            string.IsNullOrWhiteSpace(sql) ||
            sql.Length > 34 * 1024 * 1024 ||
            expected.Count == 0 ||
            !expected.SequenceEqual(
                expected.Distinct(StringComparer.Ordinal)
                    .OrderBy(x => x, StringComparer.Ordinal),
                StringComparer.Ordinal))
            return MigrationExecutionResult.RejectedBeforeExecution;

        var result =
            MigrationExecutionResult.RejectedBeforeExecution;

        try
        {
            var config = ConnectionPolicy.Validate(connectionString);

            await using var connection =
                new NpgsqlConnection(config.ConnectionString);

            await connection.OpenAsync();

            await using var transaction =
                await connection.BeginTransactionAsync();

            try
            {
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

                var actual = new List<string>();

                const string historySql = """
                    SELECT "MigrationId"
                    FROM public."__EFMigrationsHistory"
                    ORDER BY "MigrationId" COLLATE "C"
                    """;

                await using (var command = new NpgsqlCommand(
                    historySql, connection, transaction))
                await using (var reader =
                    await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                        actual.Add(reader.GetString(0));
                }

                if (!actual.SequenceEqual(
                    expected, StringComparer.Ordinal))
                    throw new InvalidOperationException();
            }
            catch (Exception)
            {
                result = MigrationExecutionResult.RollbackUnconfirmed;

                await transaction.RollbackAsync();

                result = MigrationExecutionResult.RolledBack;
                return result;
            }

            result = MigrationExecutionResult.CommitOutcomeUnknown;

            await transaction.CommitAsync();

            result =
                MigrationExecutionResult.CommittedVerificationFailed;
        }
        catch (Exception)
        {
            return result;
        }

        try
        {
            if (await MigrationHistoryVerifier.VerifyAsync(
                connectionString, expected))
                return MigrationExecutionResult.CommittedAndVerified;
        }
        catch (Exception)
        {
            return MigrationExecutionResult.CommittedVerificationFailed;
        }

        return MigrationExecutionResult.CommittedVerificationFailed;
    }
}
