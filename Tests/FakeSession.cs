namespace Markwardt.CultManager;

/// <summary>
/// A game holding only the state a test gives it. Written by hand because the mock generator cannot
/// stand in for properties of internal types.
/// </summary>
/// <param name="state">The state.</param>
internal sealed class FakeSession(GameState state) : IGameSession
{
    /// <inheritdoc />
    public event Action? Started;

    /// <inheritdoc />
    public bool Active => true;

    /// <inheritdoc />
    public GameState State { get; private set; } = state;

    /// <inheritdoc />
    public TownMap Town { get; } = new TownPlanner(new SiteCatalog()).Plan(1);

    /// <inheritdoc />
    public TownMap MapOf(Locale locale)
        => Town;

    /// <inheritdoc />
    public void Switch(GameState next)
        => State = next;

    /// <inheritdoc />
    public void New(int seed, CultIdentity? identity = null, Wariness wariness = Wariness.Ordinary)
        => Started?.Invoke();

    /// <inheritdoc />
    public void Restore(GameState state)
        => State = state;

    /// <inheritdoc />
    public void Adopt(CultIdentity identity)
        => State.Identity = identity;
}
