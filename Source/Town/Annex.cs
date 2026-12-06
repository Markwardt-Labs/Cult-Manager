namespace Markwardt.CultManager;

/// <summary>
/// A plot of the cult's land beside its home, kept bare and shut off until the upgrade that goes on it is built.
/// </summary>
internal sealed record Annex
{
    /// <summary>Gets the upgrade that is built on the plot.</summary>
    public required Upgrade Upgrade { get; init; }

    /// <summary>Gets the back corner of the plot.</summary>
    public required GridCell Origin { get; init; }

    /// <summary>Gets the size along X.</summary>
    public required int Width { get; init; }

    /// <summary>Gets the size along Y.</summary>
    public required int Depth { get; init; }
}
