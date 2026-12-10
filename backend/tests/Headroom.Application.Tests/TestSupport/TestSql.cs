using System.Diagnostics.CodeAnalysis;
using Npgsql;

namespace Headroom.Application.Tests.TestSupport;

/// <summary>
/// The only place test code builds raw SQL commands. Callers pass compile-time constants, identifiers chosen
/// by the test itself, or the embedded BLU-002-SD script; no value ever comes from outside the test assembly.
/// </summary>
internal static class TestSql
{
    private const string Justification =
        "Test-only: SQL comes from constants, test-chosen identifiers, or the embedded BLU-002-SD script.";

    /// <summary>Executes a statement and returns the affected row count.</summary>
    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = Justification)]
    public static async Task<int> ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Executes a query and returns the first column of the first row.</summary>
    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = Justification)]
    public static async Task<object?> ScalarAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Executes a query and returns every row as its columns rendered to strings.</summary>
    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = Justification)]
    public static async Task<List<string[]>> RowsAsync(NpgsqlConnection connection, string sql)
    {
        var rows = new List<string[]>();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            var row = new string[reader.FieldCount];
            for (var i = 0; i < row.Length; i++)
            {
                row[i] = Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
            }

            rows.Add(row);
        }

        return rows;
    }
}
