using Npgsql;
using SkillHorizon.Audit;
using SkillHorizon.Readiness;

namespace SkillHorizon.Framework.Tests;

/// <summary>
/// Before a person's first sealed result there is nothing to build a path from. That must come back as the
/// typed "not ready" state (the API answers 409 and the page explains it), not a generic refusal.
/// </summary>
[Collection(FrameworkCollection.Name)]
public sealed class PathPlanReadinessTests
{
    private readonly FrameworkInfrastructure _infrastructure;

    public PathPlanReadinessTests(FrameworkInfrastructure infrastructure)
    {
        _infrastructure = infrastructure;
    }

    [Fact]
    public async Task A_person_with_no_result_gets_the_not_ready_state()
    {
        await using var data = NpgsqlDataSource.Create(_infrastructure.DomainConnection);
        // Planning reads results and benchmarks only; it never writes practice rows.
        var gap = new PostgresPersonGap(data, new PostgresAuditLog(), null!);

        await Assert.ThrowsAsync<PathNotReadyException>(() => gap.PlanAsync("no-result-" + Guid.NewGuid().ToString("N")[..10], CancellationToken.None));
    }

    [Fact]
    public void Not_ready_is_still_an_invalid_operation_for_older_callers()
    {
        Assert.IsAssignableFrom<InvalidOperationException>(new PathNotReadyException());
    }
}
