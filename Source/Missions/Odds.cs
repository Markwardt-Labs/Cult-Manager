namespace Markwardt.CultManager;

/// <summary>
/// The chance of a mission succeeding and why.
/// </summary>
internal sealed record Odds
{
    /// <summary>Gets the chance in percent.</summary>
    public required int Percent { get; init; }

    /// <summary>Gets what went into it.</summary>
    public required IReadOnlyList<Factor> Factors { get; init; }
}
