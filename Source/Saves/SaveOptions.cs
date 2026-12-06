namespace Markwardt.CultManager;

/// <summary>
/// Where the saved games are kept.
/// </summary>
internal sealed record SaveOptions
{
    /// <summary>Gets the folder, which holds one file for each cult.</summary>
    public required string Folder { get; init; }

    /// <summary>Gets the file the single saved game was kept in before there were many, which is moved into the folder, or null.</summary>
    public string? Legacy { get; init; }
}
