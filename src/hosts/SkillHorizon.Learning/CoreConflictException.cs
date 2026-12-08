namespace SkillHorizon.Learning;

/// <summary>
/// The core API answered 409: the request is valid but the person's state does not allow it yet (for example,
/// a path before any assessment result). Callers can pass this on as a state rather than a failure.
/// </summary>
public sealed class CoreConflictException : InvalidOperationException
{
    public CoreConflictException(string message)
        : base(message)
    {
    }
}
