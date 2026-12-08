using Npgsql;

namespace SkillHorizon.Framework.Tests;

/// <summary>
/// Test clean-up that deletes rows together with every row that points at them. The dependent tables are
/// read from the database's own foreign keys, so a new table added by a migration is cleaned up without
/// any test having to list it.
/// </summary>
public static class TestCleanup
{
    /// <param name="table">Schema-qualified table, e.g. <c>assessment.sitting</c>.</param>
    /// <param name="where">A condition on that table's columns; it may use $1, $2… for <paramref name="values"/>.</param>
    public static async Task DeleteWithDependentsAsync(string connectionString, string table, string where, params object[] values)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await DeleteAsync(connection, transaction, table, where, values, []);
        await transaction.CommitAsync();
    }

    private static async Task DeleteAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string table,
        string where,
        object[] values,
        HashSet<string> path)
    {
        if (!path.Add(table))
            return;

        foreach (var (child, childColumns, parentColumns) in await ReferencesTo(connection, transaction, table))
        {
            if (child == table)
                continue;
            var childWhere = $"({string.Join(", ", childColumns)}) IN (SELECT {string.Join(", ", parentColumns)} FROM {table} WHERE {where})";
            await DeleteAsync(connection, transaction, child, childWhere, values, path);
        }

        await using var delete = new NpgsqlCommand($"DELETE FROM {table} WHERE {where}", connection, transaction);
        foreach (var value in values)
            delete.Parameters.AddWithValue(value);
        await delete.ExecuteNonQueryAsync();
        path.Remove(table);
    }

    private static async Task<List<(string Child, string[] ChildColumns, string[] ParentColumns)>> ReferencesTo(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string table)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT format('%I.%I', child_ns.nspname, child.relname),
                   ARRAY(SELECT quote_ident(attname) FROM unnest(fk.conkey) WITH ORDINALITY AS k(attnum, n)
                         JOIN pg_attribute ON attrelid = fk.conrelid AND pg_attribute.attnum = k.attnum ORDER BY n),
                   ARRAY(SELECT quote_ident(attname) FROM unnest(fk.confkey) WITH ORDINALITY AS k(attnum, n)
                         JOIN pg_attribute ON attrelid = fk.confrelid AND pg_attribute.attnum = k.attnum ORDER BY n)
            FROM pg_constraint AS fk
            JOIN pg_class AS child ON child.oid = fk.conrelid
            JOIN pg_namespace AS child_ns ON child_ns.oid = child.relnamespace
            WHERE fk.contype = 'f' AND fk.confrelid = $1::regclass
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue(table);
        var found = new List<(string, string[], string[])>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            found.Add((reader.GetString(0), reader.GetFieldValue<string[]>(1), reader.GetFieldValue<string[]>(2)));
        return found;
    }
}
