namespace Markwardt.CultManager;

/// <summary>
/// A few words that rise briefly from where something changed.
/// </summary>
internal sealed record Floater
{
    /// <summary>Gets what changed.</summary>
    public required string Words { get; init; }

    /// <summary>Gets what kind of news it is.</summary>
    public required Tone Tone { get; init; }

    /// <summary>Gets whom it happened to.</summary>
    public required Person Over { get; init; }
}
