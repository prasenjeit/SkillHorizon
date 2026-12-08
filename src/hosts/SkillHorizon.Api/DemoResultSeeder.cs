using Npgsql;

namespace SkillHorizon.Api;

public sealed record DemoTarget(string Code, string Name, int Rank);

public sealed record DemoLevel(string Code, string Name);

/// <summary>A demonstration result to place for one person: one level per target, one level short on the gap skill.</summary>
public sealed record DemoResult(
    string SubjectId,
    Guid ResultId,
    Guid AuthorizationId,
    Guid WaveId,
    Guid BenchmarkVersionId,
    IReadOnlyList<DemoTarget> Targets,
    IReadOnlyDictionary<int, DemoLevel> Scale,
    string? GapSkill,
    string? OmitSkill);

/// <summary>
/// Places demonstration results for the local personas. A person who already has any sealed result keeps it:
/// a demo result is written only for someone with no result at all, so a restart never puts demo levels on
/// top of a real sitting.
/// </summary>
public sealed class DemoResultSeeder
{
    private readonly NpgsqlDataSource _dataSource;

    public DemoResultSeeder(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    /// <returns>True when a demo result was written.</returns>
    public async Task<bool> SeedAsync(DemoResult demo, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        if (!await ExistsAsync(connection, transaction, "SELECT 1 FROM workforce.person WHERE employee_id = $1 AND employment_status = 'active'", demo.SubjectId, cancellationToken).ConfigureAwait(false))
            return false;
        if (await ExistsAsync(connection, transaction, "SELECT 1 FROM readiness.sealed_result WHERE subject_id = $1", demo.SubjectId, cancellationToken).ConfigureAwait(false))
            return false;

        await using (var authorization = new NpgsqlCommand(
            """
            INSERT INTO activation.sitting_authorization (
                authorization_id, token_hash, subject_id, wave_id, benchmark_version_id, created_at, expires_at, consumed_at)
            VALUES ($1, $2, $3, $4, $5, now(), now() + interval '2 hours', now())
            ON CONFLICT (authorization_id) DO NOTHING
            """,
            connection,
            transaction))
        {
            authorization.Parameters.AddWithValue(demo.AuthorizationId);
            authorization.Parameters.AddWithValue("persona-auth-" + demo.SubjectId);
            authorization.Parameters.AddWithValue(demo.SubjectId);
            authorization.Parameters.AddWithValue(demo.WaveId);
            authorization.Parameters.AddWithValue(demo.BenchmarkVersionId);
            await authorization.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO readiness.sealed_result (
                result_id, authorization_id, subject_id, benchmark_version_id, wave_id, sealed_at)
            VALUES ($1, $2, $3, $4, $5, now())
            ON CONFLICT (result_id) DO NOTHING
            RETURNING result_id
            """,
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(demo.ResultId);
            insert.Parameters.AddWithValue(demo.AuthorizationId);
            insert.Parameters.AddWithValue(demo.SubjectId);
            insert.Parameters.AddWithValue(demo.BenchmarkVersionId);
            insert.Parameters.AddWithValue(demo.WaveId);
            if (await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not Guid)
                return false;
        }

        foreach (var target in demo.Targets)
        {
            if (string.Equals(target.Code, demo.OmitSkill, StringComparison.Ordinal))
                continue;
            var rank = string.Equals(target.Code, demo.GapSkill, StringComparison.Ordinal) && target.Rank > 1 ? target.Rank - 1 : target.Rank;
            if (!demo.Scale.TryGetValue(rank, out var level))
                continue;
            await using var proficiency = new NpgsqlCommand(
                """
                INSERT INTO readiness.proficiency (
                    result_id, skill_code, skill_name, proficiency_rank, proficiency_code, proficiency_name)
                VALUES ($1, $2, $3, $4, $5, $6)
                ON CONFLICT (result_id, skill_code) DO NOTHING
                """,
                connection,
                transaction);
            proficiency.Parameters.AddWithValue(demo.ResultId);
            proficiency.Parameters.AddWithValue(target.Code);
            proficiency.Parameters.AddWithValue(target.Name);
            proficiency.Parameters.AddWithValue(rank);
            proficiency.Parameters.AddWithValue(level.Code);
            proficiency.Parameters.AddWithValue(level.Name);
            await proficiency.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    private static async Task<bool> ExistsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string sql,
        string parameter,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue(parameter);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }
}
