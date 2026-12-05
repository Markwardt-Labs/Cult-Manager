namespace Markwardt.CultManager;

/// <summary>
/// One level of the cult's reputation: what it brings into view and what now earns more.
/// </summary>
internal sealed record ReputationStep
{
    /// <summary>Gets the level, from 1.</summary>
    public required int Level { get; init; }

    /// <summary>Gets the act it belongs to, from 1.</summary>
    public required int Act { get; init; }

    /// <summary>Gets the title.</summary>
    public required string Title { get; init; }

    /// <summary>Gets what happens.</summary>
    public required string Story { get; init; }

    /// <summary>Gets how to earn reputation at this level.</summary>
    public required string Advice { get; init; }

    /// <summary>Gets the reputation that must be earned at this level to rise past it.</summary>
    public required int Needed { get; init; }

    /// <summary>Gets how many times over a sum of the first days is worth at this level, so that it still matters.</summary>
    public required int Worth { get; init; }

    /// <summary>Gets the highest standing of person who will hear the cult out at this level.</summary>
    public required int Reaches { get; init; }

    /// <summary>Gets the parts of the game it brings into view.</summary>
    public IReadOnlyList<Feature> Reveals { get; init; } = [];

    /// <summary>Gets what earns reputation at this level, and at no other.</summary>
    public required IReadOnlyList<ReputationSource> Sources { get; init; }
}
