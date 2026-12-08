extern alias ApiHost;

using Npgsql;
using SkillHorizon.Database;
using ApiHost::SkillHorizon.Api;

namespace SkillHorizon.Framework.Tests;

/// <summary>
/// The L&amp;D demo step creates a taxonomy draft once. After that draft is published its id is taken, and the
/// step used to crash the API on start-up with a duplicate key. Each test runs on its own fresh database.
/// </summary>
[Collection(FrameworkCollection.Name)]
public sealed class LdBoardFixtureTests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public LdBoardFixtureTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task Start_up_survives_after_the_demo_draft_was_published()
    {
        var connection = await FreshDomain();
        await Execute(connection, "INSERT INTO taxonomy.version (taxonomy_version_id, version_number, status, published_at, created_at) VALUES ($1, 1, 'published', now(), now())", LdBoardFixture.DraftVersionId);
        await using var data = NpgsqlDataSource.Create(connection);

        await new LdBoardFixture(data, "local").LoadAsync(CancellationToken.None);
        await new LdBoardFixture(data, "local").LoadAsync(CancellationToken.None);

        Assert.Equal(0, await Count(connection, "SELECT count(*) FROM taxonomy.version WHERE status = 'draft'"));
        Assert.Equal("published", await Scalar<string>(connection, "SELECT status FROM taxonomy.version WHERE taxonomy_version_id = $1", LdBoardFixture.DraftVersionId));
    }

    [Fact]
    public async Task The_demo_draft_is_still_created_when_its_id_is_free()
    {
        var connection = await FreshDomain();
        await Execute(connection, "INSERT INTO taxonomy.version (taxonomy_version_id, version_number, status, published_at, created_at) VALUES ($1, 1, 'published', now(), now())", Guid.NewGuid());
        await using var data = NpgsqlDataSource.Create(connection);

        await new LdBoardFixture(data, "local").LoadAsync(CancellationToken.None);

        Assert.Equal("draft", await Scalar<string>(connection, "SELECT status FROM taxonomy.version WHERE taxonomy_version_id = $1", LdBoardFixture.DraftVersionId));
        Assert.Equal(2, await Count(connection, "SELECT version_number FROM taxonomy.version WHERE taxonomy_version_id = $1", LdBoardFixture.DraftVersionId));
    }

    [Fact]
    public async Task An_existing_draft_is_reused_not_duplicated()
    {
        var connection = await FreshDomain();
        var draft = Guid.NewGuid();
        await Execute(connection, "INSERT INTO taxonomy.version (taxonomy_version_id, version_number, status, published_at, created_at) VALUES ($1, 1, 'published', now(), now())", Guid.NewGuid());
        await Execute(connection, "INSERT INTO taxonomy.version (taxonomy_version_id, version_number, status, created_at) VALUES ($1, 2, 'draft', now())", draft);
        await using var data = NpgsqlDataSource.Create(connection);

        await new LdBoardFixture(data, "local").LoadAsync(CancellationToken.None);

        Assert.Equal(1, await Count(connection, "SELECT count(*) FROM taxonomy.version WHERE status = 'draft'"));
        Assert.Equal(0, await Count(connection, "SELECT count(*) FROM taxonomy.version WHERE taxonomy_version_id = $1", LdBoardFixture.DraftVersionId));
    }

    /// <summary>A new database on the test server with the real domain migrations applied.</summary>
    private async Task<string> FreshDomain()
    {
        var name = "ldboard_" + Guid.NewGuid().ToString("N")[..12];
        var connection = new NpgsqlConnectionStringBuilder(_infrastructure.DomainConnection) { Database = name }.ConnectionString;
        SchemaMigrator.ApplyDomain(connection);
        return connection;
    }

    private static async Task Execute(string connection, string sql, params object[] parameters)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> Count(string connection, string sql, params object[] parameters) =>
        Convert.ToInt32(await Scalar<object>(connection, sql, parameters) ?? 0);

    private static async Task<T?> Scalar<T>(string connection, string sql, params object[] parameters)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter);
        return (T?)await command.ExecuteScalarAsync();
    }
}
