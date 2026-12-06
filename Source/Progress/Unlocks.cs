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
internal sealed class Unlocks(IGameSession session, IReputationCatalog levels) : IUnlocks
{
    /// <inheritdoc />
    public bool Has(Feature feature)
        => feature switch
        {
            Feature.City => session.State.Locale == Locale.City && Reached(feature),
            Feature.Home => session.State.Locale == Locale.Valley && Reached(feature),
            _ => Reached(feature),
        };

    private bool Reached(Feature feature)
        => levels.All.Take(session.State.Level).Any(step => step.Reveals.Contains(feature));
}
