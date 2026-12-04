namespace Markwardt.CultManager;

/// <summary>
/// A short piece of a line lying on the ground.
/// </summary>
internal sealed record GroundLine
{
    /// <summary>Gets where it starts, in world pixels.</summary>
    public required Vector2 From { get; init; }

    /// <summary>Gets where it ends, in world pixels.</summary>
    public required Vector2 To { get; init; }

    /// <summary>Gets the depth it is drawn at: whatever stands further down the screen covers it.</summary>
    public required float Depth { get; init; }
}
