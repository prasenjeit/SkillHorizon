extern alias ApiHost;

using Npgsql;
using ApiHost::SkillHorizon.Api;

namespace SkillHorizon.Framework.Tests;

/// <summary>
/// The local demo step places a result for persona accounts on every API start. It must never put demo levels
/// on top of a person's real sealed result (it used to: a restart replaced a real sitting with "all at target").
/// </summary>
[Collection(FrameworkCollection.Name)]
public sealed class DemoResultSeederTests
{
    private static readonly DemoTarget[] Targets =
    [
        new("skill-a", "Skill A", 2),
        new("skill-b", "Skill B", 3),
        new("skill-c", "Skill C", 2)
    ];

    private static readonly Dictionary<int, DemoLevel> Scale = new()
    {
        [1] = new DemoLevel("awareness", "Awareness"),
        [2] = new DemoLevel("working", "Working"),
        [3] = new DemoLevel("practitioner", "Practitioner")
    };

    private readonly FrameworkInfrastructure _infrastructure;

    public DemoResultSeederTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task A_person_with_no_result_gets_the_demo_result()
    {
        var subject = await NewPerson("active");
        var wave = await NewWave();
        await using var data = NpgsqlDataSource.Create(_infrastructure.DomainConnection);

        var wrote = await new DemoResultSeeder(data).SeedAsync(Demo(subject, wave, gapSkill: "skill-b", omitSkill: "skill-c"), CancellationToken.None);

        Assert.True(wrote);
        Assert.Equal(1, await Count("SELECT count(*) FROM readiness.sealed_result WHERE subject_id = $1", subject));
        Assert.Equal(2, await Count("SELECT proficiency_rank FROM readiness.proficiency AS p JOIN readiness.sealed_result AS r ON r.result_id = p.result_id WHERE r.subject_id = $1 AND p.skill_code = 'skill-b'", subject));
        Assert.Equal(0, await Count("SELECT count(*) FROM readiness.proficiency AS p JOIN readiness.sealed_result AS r ON r.result_id = p.result_id WHERE r.subject_id = $1 AND p.skill_code = 'skill-c'", subject));
    }

    [Fact]
    public async Task A_real_result_is_never_covered_by_a_demo_result()
    {
        var subject = await NewPerson("active");
        var wave = await NewWave();
        var real = await RealResult(subject, wave, rank: 1);
        await using var data = NpgsqlDataSource.Create(_infrastructure.DomainConnection);

        var wrote = await new DemoResultSeeder(data).SeedAsync(Demo(subject, wave, gapSkill: null, omitSkill: null), CancellationToken.None);

        Assert.False(wrote);
        Assert.Equal(1, await Count("SELECT count(*) FROM readiness.sealed_result WHERE subject_id = $1", subject));
        Assert.Equal(real, await Single<Guid>("SELECT result_id FROM readiness.sealed_result WHERE subject_id = $1 ORDER BY sealed_at DESC LIMIT 1", subject));
        Assert.Equal(1, await Count("SELECT proficiency_rank FROM readiness.proficiency AS p JOIN readiness.sealed_result AS r ON r.result_id = p.result_id WHERE r.subject_id = $1 AND p.skill_code = 'skill-a' ORDER BY r.sealed_at DESC LIMIT 1", subject));
    }

    [Fact]
    public async Task Running_the_demo_step_again_changes_nothing()
    {
        var subject = await NewPerson("active");
        var wave = await NewWave();
        await using var data = NpgsqlDataSource.Create(_infrastructure.DomainConnection);
        var seeder = new DemoResultSeeder(data);

        Assert.True(await seeder.SeedAsync(Demo(subject, wave, null, null), CancellationToken.None));
        Assert.False(await seeder.SeedAsync(Demo(subject, wave, null, null), CancellationToken.None));
        Assert.False(await seeder.SeedAsync(Demo(subject, wave, "skill-a", null), CancellationToken.None));

        Assert.Equal(1, await Count("SELECT count(*) FROM readiness.sealed_result WHERE subject_id = $1", subject));
    }

    [Fact]
    public async Task A_person_who_has_left_gets_no_demo_result()
    {
        var subject = await NewPerson("closed");
        var wave = await NewWave();
        await using var data = NpgsqlDataSource.Create(_infrastructure.DomainConnection);

        Assert.False(await new DemoResultSeeder(data).SeedAsync(Demo(subject, wave, null, null), CancellationToken.None));
        Assert.Equal(0, await Count("SELECT count(*) FROM readiness.sealed_result WHERE subject_id = $1", subject));
    }

    private static DemoResult Demo(string subject, (Guid WaveId, Guid BenchmarkVersionId) wave, string? gapSkill, string? omitSkill) =>
        new(subject, Guid.NewGuid(), Guid.NewGuid(), wave.WaveId, wave.BenchmarkVersionId, Targets, Scale, gapSkill, omitSkill);

    private async Task<string> NewPerson(string status)
    {
        var subject = "seed-test-" + Guid.NewGuid().ToString("N")[..10];
        await Execute(
            """
            INSERT INTO workforce.person (
                employee_id, legal_entity_id, country_code, manager_employee_id, employment_status,
                personal_learning_assigned, display_name, closed_at, projected_at, joined_at)
            VALUES ($1, 'LE-TEST', 'IN', NULL, $2, false, $1, CASE WHEN $2 = 'closed' THEN now() END, now(), now())
            """,
            subject,
            status);
        return subject;
    }

    private async Task<(Guid WaveId, Guid BenchmarkVersionId)> NewWave()
    {
        var wave = (Guid.NewGuid(), Guid.NewGuid());
        await Execute("INSERT INTO activation.wave (wave_id, benchmark_version_id, population, created_at) VALUES ($1, $2, 1, now())", wave.Item1, wave.Item2);
        return wave;
    }

    /// <summary>A result as a real sitting leaves it: sealed earlier than any demo run, one level per skill.</summary>
    private async Task<Guid> RealResult(string subject, (Guid WaveId, Guid BenchmarkVersionId) wave, int rank)
    {
        var authorization = Guid.NewGuid();
        var result = Guid.NewGuid();
        await Execute(
            """
            INSERT INTO activation.sitting_authorization (
                authorization_id, token_hash, subject_id, wave_id, benchmark_version_id, created_at, expires_at, consumed_at)
            VALUES ($1, $2, $3, $4, $5, now() - interval '1 day', now(), now() - interval '1 day')
            """,
            authorization, "real-" + authorization, subject, wave.WaveId, wave.BenchmarkVersionId);
        await Execute(
            "INSERT INTO readiness.sealed_result (result_id, authorization_id, subject_id, benchmark_version_id, wave_id, sealed_at) VALUES ($1, $2, $3, $4, $5, now() - interval '1 day')",
            result, authorization, subject, wave.BenchmarkVersionId, wave.WaveId);
        foreach (var target in Targets)
        {
            await Execute(
                "INSERT INTO readiness.proficiency (result_id, skill_code, skill_name, proficiency_rank, proficiency_code, proficiency_name) VALUES ($1, $2, $3, $4, $5, $6)",
                result, target.Code, target.Name, rank, Scale[rank].Code, Scale[rank].Name);
        }

        return result;
    }

    private async Task Execute(string sql, params object[] parameters)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<int> Count(string sql, params object[] parameters) =>
        Convert.ToInt32(await Single<object>(sql, parameters) ?? 0);

    private async Task<T?> Single<T>(string sql, params object[] parameters)
    {
        await using var connection = new NpgsqlConnection(_infrastructure.DomainConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter);
        return (T?)await command.ExecuteScalarAsync();
    }
}
