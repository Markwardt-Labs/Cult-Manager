namespace Markwardt.CultManager;

/// <summary>
/// The fixed facts of one rival cult.
/// </summary>
internal sealed record RivalCult
{
    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it holds in the city.</summary>
    public required Hold Hold { get; init; }

    /// <summary>Gets its home town.</summary>
    public required Destination Home { get; init; }

    /// <summary>Gets what is said of it.</summary>
    public required string Blurb { get; init; }
}
