namespace Markwardt.CultManager;

/// <summary>
/// One way of answering a happening.
/// </summary>
internal sealed record HappeningChoice
{
    /// <summary>Gets the words on its button.</summary>
    public required string Text { get; init; }

    /// <summary>Gets the funds it costs in the first days; later levels pay many times as much.</summary>
    public int Funds { get; init; }

    /// <summary>Gets the supplies it costs.</summary>
    public int Supplies { get; init; }

    /// <summary>Gets the chance it goes well, shown on its button, or null where there is nothing to weigh.</summary>
    public Func<Person?, double>? Chance { get; init; }

    /// <summary>
    /// Gets what it does to whomever the happening concerns, null for nobody, returning the news of it.
    /// </summary>
    public required Func<Person?, (string Words, Tone Tone)> Outcome { get; init; }
}
