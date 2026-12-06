namespace Markwardt.CultManager;

/// <summary>
/// One cult's saved game, as listed.
/// </summary>
internal sealed record SavedGame
{
    /// <summary>Gets which cult it is.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the line that tells it from the others.</summary>
    public required string Summary { get; init; }

    /// <summary>Gets when it was last written.</summary>
    public required DateTime Saved { get; init; }

    /// <summary>Gets whether it can be opened by this version.</summary>
    public required bool Readable { get; init; }
}
