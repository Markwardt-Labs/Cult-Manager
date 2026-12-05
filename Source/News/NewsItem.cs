namespace Markwardt.CultManager;

/// <summary>
/// One piece of news.
/// </summary>
internal sealed record NewsItem
{
    /// <summary>Gets the words.</summary>
    public required string Text { get; init; }

    /// <summary>Gets how it reads.</summary>
    public required Tone Tone { get; init; }

    /// <summary>Gets who it is about, or -1.</summary>
    public int Person { get; init; } = -1;

    /// <summary>Gets where it happened, or -1.</summary>
    public int Site { get; init; } = -1;
}
