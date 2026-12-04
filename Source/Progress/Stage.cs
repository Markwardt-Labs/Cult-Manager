namespace Markwardt.CultManager;

/// <summary>
/// A step on the cult's climb, which brings one new thing to learn.
/// </summary>
internal sealed record Stage
{
    /// <summary>Gets the number, from 1.</summary>
    public required int Number { get; init; }

    /// <summary>Gets the act it belongs to, from 1.</summary>
    public required int Act { get; init; }

    /// <summary>Gets the title.</summary>
    public required string Title { get; init; }

    /// <summary>Gets what happens.</summary>
    public required string Story { get; init; }

    /// <summary>Gets how to get through it.</summary>
    public required string Advice { get; init; }

    /// <summary>Gets the parts of the game it brings into view.</summary>
    public IReadOnlyList<Feature> Reveals { get; init; } = [];

    /// <summary>Gets what must be done to move on.</summary>
    public required IReadOnlyList<Objective> Objectives { get; init; }
}
