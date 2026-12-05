namespace Markwardt.CultManager;

/// <summary>
/// Something that can happen to the cult, and the ways of answering it.
/// </summary>
internal sealed record Happening
{
    /// <summary>Gets which it is.</summary>
    public required HappeningKind Kind { get; init; }

    /// <summary>Gets its heading.</summary>
    public required string Title { get; init; }

    /// <summary>Gets what is told, where <c>{name}</c> is whom it concerns.</summary>
    public required string Story { get; init; }

    /// <summary>Gets the first reputation level at which it can happen.</summary>
    public required int ReputationLevel { get; init; }

    /// <summary>
    /// Gets how to find whom it would concern: their identifier, -1 for nobody in particular, or null when
    /// it cannot happen as things stand.
    /// </summary>
    public Func<int?> Subject { get; init; } = () => -1;

    /// <summary>Gets the answers, at least one of which costs nothing.</summary>
    public required IReadOnlyList<HappeningChoice> Choices { get; init; }
}
