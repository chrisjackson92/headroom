// Schema snapshot (GOV-002 §7, SPR-001-BE T-003): every table, column, type, nullability, default, index,
// and constraint of the migrated database, compared with Snapshots/schema.txt. The snapshot was reviewed line
// by line against BLU-002. On mismatch the actual schema is written to Snapshots/schema.received.txt.
using System.Text;
using Headroom.Application.Tests.TestSupport;
using Npgsql;

namespace Headroom.Application.Tests.Persistence;

/// <summary>Detects any drift between the migrations and the approved schema.</summary>
public sealed class SchemaSnapshotTests(PostgresFixture fixture)
{
    private const string ColumnsSql = """
        SELECT 'column ' || table_name || '.' || column_name || ' ' || data_type
             || CASE WHEN character_maximum_length IS NOT NULL THEN '(' || character_maximum_length || ')' ELSE '' END
             || CASE WHEN data_type = 'numeric' THEN '(' || numeric_precision || ',' || numeric_scale || ')' ELSE '' END
             || CASE is_nullable WHEN 'YES' THEN ' NULL' ELSE ' NOT NULL' END
             || COALESCE(' DEFAULT ' || column_default, '')
        FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name <> '__EFMigrationsHistory'
        ORDER BY table_name COLLATE "C", column_name COLLATE "C"
        """;

    private const string IndexesSql = """
        SELECT 'index ' || indexdef FROM pg_indexes
        WHERE schemaname = 'public' AND tablename <> '__EFMigrationsHistory'
        ORDER BY tablename COLLATE "C", indexname COLLATE "C"
        """;

    private const string ConstraintsSql = """
        SELECT 'constraint ' || c.conrelid::regclass::text || ' ' || c.conname || ' ' || pg_get_constraintdef(c.oid)
        FROM pg_constraint c
        WHERE c.connamespace = 'public'::regnamespace AND c.conrelid::regclass::text <> '"__EFMigrationsHistory"'
        ORDER BY c.conrelid::regclass::text COLLATE "C", c.conname COLLATE "C"
        """;

    /// <summary>The migrated schema equals the approved snapshot.</summary>
    [Fact]
    public async Task MigratedSchemaMatchesApprovedSnapshot()
    {
        var actual = await ReadSchemaAsync(fixture.ConnectionString);
        var expected = ReadExpected();

        if (actual != expected)
        {
            await File.WriteAllTextAsync(SnapshotPath("schema.received.txt"), actual, TestContext.Current.CancellationToken);
        }

        actual.ShouldBe(expected, "Schema drifted from Snapshots/schema.txt; see schema.received.txt. Update BLU-002 first.");
    }

    private static async Task<string> ReadSchemaAsync(string connectionString)
    {
        var builder = new StringBuilder();
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        foreach (var sql in new[] { ColumnsSql, IndexesSql, ConstraintsSql })
        {
            foreach (var row in await TestSql.RowsAsync(connection, sql))
            {
                builder.Append(row[0]).Append('\n');
            }
        }

        return builder.ToString();
    }

    private static string ReadExpected()
    {
        using var stream = typeof(SchemaSnapshotTests).Assembly.GetManifestResourceStream(
            "Headroom.Application.Tests.Persistence.Snapshots.schema.txt");
        if (stream is null)
        {
            return string.Empty;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    // Walks up from the test output directory ([CallerFilePath] is "/_/..." under ContinuousIntegrationBuild).
    private static string SnapshotPath(string fileName)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var snapshots = Path.Combine(dir.FullName, "backend", "tests", "Headroom.Application.Tests", "Persistence", "Snapshots");
            if (Directory.Exists(snapshots))
            {
                return Path.Combine(snapshots, fileName);
            }
        }

        return Path.Combine(AppContext.BaseDirectory, fileName);
    }
}
