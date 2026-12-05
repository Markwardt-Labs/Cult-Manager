namespace Markwardt.CultManager;

/// <summary>
/// One way of earning reputation at a level.
/// </summary>
/// <param name="Deed">What is done.</param>
/// <param name="Points">The reputation it earns each time.</param>
/// <param name="Text">What the player is told.</param>
internal sealed record ReputationSource(Deed Deed, int Points, string Text)
{
    /// <summary>Gets where it is worked on, or null when there is nowhere in particular to go.</summary>
    public Lead? Lead { get; init; }
}
