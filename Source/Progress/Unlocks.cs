namespace Markwardt.CultManager;

/// <summary>
/// Which parts of the game have come into view.
/// </summary>
internal interface IUnlocks
{
    /// <summary>
    /// Tells whether a part of the game is in view yet.
    /// </summary>
    /// <param name="feature">The part.</param>
    /// <returns>Whether it is.</returns>
    bool Has(Feature feature);
}

/// <inheritdoc />
internal sealed class Unlocks(IGameSession session, IStageCatalog stages) : IUnlocks
{
    /// <inheritdoc />
    public bool Has(Feature feature)
        => stages.All.Take(session.State.Cult.Stage).Any(stage => stage.Reveals.Contains(feature));
}
