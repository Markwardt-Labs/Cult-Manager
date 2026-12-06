namespace Markwardt.CultManager;

/// <summary>
/// One thing that adds to a commodity or takes from it, day after day.
/// </summary>
internal sealed record Flow
{
    /// <summary>Gets what it adds to or takes from.</summary>
    public required Commodity Commodity { get; init; }

    /// <summary>Gets the words for where it comes from or goes.</summary>
    public required string Source { get; init; }

    /// <summary>Gets how much it changes the commodity in a day, negative where it takes.</summary>
    public required double Daily { get; init; }

    /// <summary>Gets a value indicating whether it is settled at midnight rather than earned by the hour.</summary>
    public bool Nightly { get; init; }
}
