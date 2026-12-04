namespace Markwardt.CultManager;

/// <summary>
/// Where a planned mission goes and who goes on it.
/// </summary>
internal sealed record Outing
{
    /// <summary>Gets the target place.</summary>
    public required int Site { get; init; }

    /// <summary>Gets the team.</summary>
    public required List<int> Members { get; init; }

    /// <summary>Gets whether the place was home, which moves when the cult does.</summary>
    public bool AtHome { get; init; }
}
