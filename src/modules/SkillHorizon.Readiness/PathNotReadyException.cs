namespace SkillHorizon.Readiness;

/// <summary>
/// The person has no sealed result against a published benchmark yet, so there is nothing to build a path
/// from. This is a normal state before the first assessment, not a failure.
/// </summary>
public sealed class PathNotReadyException : InvalidOperationException
{
    public PathNotReadyException()
        : base("Your path is built from your assessment result. Finish your assessment first.")
    {
    }
}
