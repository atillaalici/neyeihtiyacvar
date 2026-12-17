using Npgsql;

internal static class MigrationHistoryVerifier
{
    public static async Task<bool> VerifyAsync(
        string connectionString,
        IReadOnlyList<string> expected)
    {
        if (expected.Count == 0 ||
            !expected.SequenceEqual(
                expected.Distinct(StringComparer.Ordinal)
                    .OrderBy(x => x, StringComparer.Ordinal),
                StringComparer.Ordinal))
            return false;

        var config = ConnectionPolicy.Validate(connectionString);

        await using var connection =
            new NpgsqlConnection(config.ConnectionString);

        await connection.OpenAsync();

        await using var transaction =
            await connection.BeginTransactionAsync();

        await using (var command = new NpgsqlCommand(
            "SET TRANSACTION READ ONLY",
            connection, transaction))
        {
            await command.ExecuteNonQueryAsync();
        }

        const string sql = """
            SELECT "MigrationId"
            FROM public."__EFMigrationsHistory"
            ORDER BY "MigrationId" COLLATE "C"
            """;

        var actual = new List<string>();

        await using (var command = new NpgsqlCommand(
            sql, connection, transaction))
        await using (var reader =
            await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                actual.Add(reader.GetString(0));
        }

        await transaction.RollbackAsync();

        return actual.SequenceEqual(
            expected, StringComparer.Ordinal);
    }
}
