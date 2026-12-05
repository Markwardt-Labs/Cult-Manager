namespace Markwardt.CultManager;

/// <summary>
/// What a midnight does to every follower's loyalty, and why.
/// </summary>
internal sealed record Mood
{
    /// <summary>Gets each thing that weighs on them, with its pull on loyalty.</summary>
    public required IReadOnlyList<(string Cause, double Pull)> Causes { get; init; }

    /// <summary>Gets the change to each follower's loyalty.</summary>
    public double Change => Causes.Sum(cause => cause.Pull);

    /// <summary>Gets what weighs against them, in words, or an empty string.</summary>
    public string Troubles => string.Join(", ", Causes.Where(cause => cause.Pull < 0).Select(cause => cause.Cause.ToLowerInvariant()));
}
