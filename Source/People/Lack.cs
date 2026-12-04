namespace Markwardt.CultManager;

/// <summary>
/// A need put into words.
/// </summary>
internal sealed record Lack
{
    /// <summary>Gets a few words for a list.</summary>
    public required string Short { get; init; }

    /// <summary>Gets the sentence that says what is wrong.</summary>
    public required string Story { get; init; }

    /// <summary>Gets what meeting it does.</summary>
    public required string Help { get; init; }
}
