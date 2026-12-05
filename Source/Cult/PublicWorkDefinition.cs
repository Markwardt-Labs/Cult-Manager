namespace Markwardt.CultManager;

/// <summary>
/// What a good work costs and brings.
/// </summary>
internal sealed record PublicWorkDefinition
{
    /// <summary>Gets which it is.</summary>
    public required PublicWork Kind { get; init; }

    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what it brings, as told to the player.</summary>
    public required string Brings { get; init; }

    /// <summary>Gets the kind of place it stands at.</summary>
    public required SiteKind At { get; init; }

    /// <summary>Gets the funds it takes.</summary>
    public required int Funds { get; init; }

    /// <summary>Gets the supplies it takes.</summary>
    public int Supplies { get; init; }
}
