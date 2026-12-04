namespace Markwardt.CultManager;

/// <summary>
/// One line of the cult's journal.
/// </summary>
internal sealed record JournalEntry
{
    /// <summary>Gets the game minute it happened.</summary>
    public required double Minutes { get; init; }

    /// <summary>Gets the words.</summary>
    public required string Text { get; init; }

    /// <summary>Gets how it reads.</summary>
    public required Tone Tone { get; init; }

    /// <summary>Gets who it is about, or -1.</summary>
    public int Person { get; init; } = -1;

    /// <summary>Gets where it happened, or -1.</summary>
    public int Site { get; init; } = -1;
}
