namespace Markwardt.CultManager;

/// <summary>
/// One step of the cult's rise.
/// </summary>
internal sealed record Stage
{
    /// <summary>Gets the number, 1 to 20.</summary>
    public required int Number { get; init; }

    /// <summary>Gets the act, 1 to 4.</summary>
    public int Act => ((Number - 1) / 5) + 1;

    /// <summary>Gets the title.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the words that open the stage.</summary>
    public required string Story { get; init; }

    /// <summary>Gets what the player learns to do.</summary>
    public required string Advice { get; init; }

    /// <summary>Gets what must be done to move on.</summary>
    public required IReadOnlyList<Objective> Objectives { get; init; }
}
