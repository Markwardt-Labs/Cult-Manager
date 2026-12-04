namespace Markwardt.CultManager;

/// <summary>
/// A happening that waits for the prophet's answer.
/// </summary>
internal sealed record PendingHappening
{
    /// <summary>Gets which happening it is.</summary>
    public required HappeningKind Kind { get; init; }

    /// <summary>Gets whom it concerns, or -1 for nobody in particular.</summary>
    public required int Person { get; init; }
}
