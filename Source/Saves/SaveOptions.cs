namespace Markwardt.CultManager;

/// <summary>
/// Where the saved game is kept.
/// </summary>
internal sealed record SaveOptions
{
    /// <summary>Gets the file path.</summary>
    public required string Path { get; init; }
}
