using Headroom.Application.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Headroom.Application.Tests.Persistence;

/// <summary>Reference seed (BLU-002-SD §2, §5; SPR-001-BE T-004).</summary>
public sealed class SeedDataTests(PostgresFixture fixture)
{
    private static readonly string[] SeedTables = ["budget_styles", "category_templates", "provider_category_map"];

    /// <summary>The BLU-002-SD §5 verification query returns the documented counts.</summary>
    [Fact]
    public async Task VerificationQueryReturnsDocumentedCounts()
    {
        const string sql = """
            SELECT 'budget_styles' t, COUNT(*) FROM budget_styles
            UNION ALL SELECT 'category_templates', COUNT(*) FROM category_templates
            UNION ALL SELECT 'category_template_leaves', COUNT(*) FROM category_templates WHERE parent_code IS NOT NULL
            UNION ALL SELECT 'provider_category_map', COUNT(*) FROM provider_category_map
            UNION ALL SELECT 'default_style', COUNT(*) FROM budget_styles WHERE is_default
            """;
        var counts = new Dictionary<string, long>(StringComparer.Ordinal);
        await using var connection = await OpenAsync();
        foreach (var row in await TestSql.RowsAsync(connection, sql))
        {
            counts[row[0]] = long.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture);
        }

        counts.ShouldBe(new Dictionary<string, long>(StringComparer.Ordinal)
        {
            ["budget_styles"] = 6,
            ["category_templates"] = 47,
            ["category_template_leaves"] = 33,
            ["provider_category_map"] = 39,
            ["default_style"] = 1,
        });
    }

    /// <summary>The migration's rows are identical to the BLU-002-SD SQL replayed into a scratch schema.</summary>
    [Fact]
    public async Task SeededRowsEqualTheBlueprintSql()
    {
        await using var connection = await OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await ExecuteAsync(connection, "CREATE SCHEMA sd_ref");
        foreach (var table in SeedTables)
        {
            await ExecuteAsync(connection, $"CREATE TABLE sd_ref.{table} (LIKE public.{table} INCLUDING ALL)");
        }

        await ExecuteAsync(connection, "SET LOCAL search_path TO sd_ref");
        await ExecuteAsync(connection, ReadBlueprintSql());
        await ExecuteAsync(connection, "SET LOCAL search_path TO public");

        foreach (var table in SeedTables)
        {
            var difference = await ScalarAsync(
                connection,
                $"SELECT COUNT(*) FROM ((TABLE public.{table} EXCEPT TABLE sd_ref.{table}) UNION ALL (TABLE sd_ref.{table} EXCEPT TABLE public.{table})) d");
            difference.ShouldBe(0L, $"{table} differs from BLU-002-SD");
        }

        await transaction.RollbackAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Re-running the seed (blueprint SQL and migrations) changes nothing.</summary>
    [Fact]
    public async Task RunningTheSeedTwiceChangesNothing()
    {
        var connectionString = await fixture.CreateDatabaseAsync("headroom_seed_twice", migrate: true);
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        var before = await ChecksumAsync(connection);

        (await TestSql.ExecuteAsync(connection, ReadBlueprintSql())).ShouldBe(0);

        await using (var db = fixture.CreateContext(null, connectionString))
        {
            await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
        }

        (await ChecksumAsync(connection)).ShouldBe(before);
    }

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    private static async Task<string> ChecksumAsync(NpgsqlConnection connection)
    {
        var parts = new List<string>();
        foreach (var table in SeedTables)
        {
            parts.Add((string)(await TestSql.ScalarAsync(
                connection, $"SELECT md5(string_agg(t::text, '|' ORDER BY t::text)) FROM {table} t"))!);
        }

        parts.Add((string)(await TestSql.ScalarAsync(connection, "SELECT string_agg(name, ',') FROM roles"))!);
        return string.Join(';', parts);
    }

    private static Task<int> ExecuteAsync(NpgsqlConnection connection, string sql) => TestSql.ExecuteAsync(connection, sql);

    private static async Task<long> ScalarAsync(NpgsqlConnection connection, string sql) =>
        (long)(await TestSql.ScalarAsync(connection, sql))!;

    private static string ReadBlueprintSql()
    {
        using var stream = typeof(SeedDataTests).Assembly.GetManifestResourceStream(
            "Headroom.Application.Tests.Persistence.Seed.blu-002-sd.sql")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
