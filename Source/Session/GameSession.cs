namespace Markwardt.CultManager;

/// <summary>
/// Holds the one game being played: its saved state and the town built for it.
/// </summary>
internal interface IGameSession
{
    /// <summary>
    /// Raised when a game is started or restored.
    /// </summary>
    event Action? Started;

    /// <summary>
    /// Gets whether a game is under way.
    /// </summary>
    bool Active { get; }

    /// <summary>
    /// Gets the state of the game.
    /// </summary>
    GameState State { get; }

    /// <summary>
    /// Gets the town.
    /// </summary>
    TownMap Town { get; }

    /// <summary>
    /// Starts a new game.
    /// </summary>
    /// <param name="seed">The seed of the town.</param>
    void New(int seed);

    /// <summary>
    /// Takes up a saved game.
    /// </summary>
    /// <param name="state">The saved state.</param>
    void Restore(GameState state);
}

/// <inheritdoc />
internal sealed class GameSession(ITownPlanner planner, IPopulationBuilder population) : IGameSession
{
    private GameState? state;
    private TownMap? town;

    /// <inheritdoc />
    public event Action? Started;

    /// <inheritdoc />
    public bool Active => state is not null;

    /// <inheritdoc />
    public GameState State => state ?? throw new InvalidOperationException("No game is under way.");

    /// <inheritdoc />
    public TownMap Town => town ?? throw new InvalidOperationException("No game is under way.");

    /// <inheritdoc />
    public void New(int seed)
    {
        town = planner.Plan(seed);
        state = new GameState { Seed = seed, People = population.Populate(town, seed) };
        Site sanctum = town.First(SiteKind.Headquarters);
        state.Prophet.Position = sanctum.Entrance.Center;
        state.Prophet.At = sanctum.Id;
        state.Prophet.Goal = sanctum.Id;
        state.Prophet.Activity = Activity.Waiting;
        Started?.Invoke();
    }

    /// <inheritdoc />
    public void Restore(GameState state)
    {
        town = planner.Plan(state.Seed);
        this.state = state;
        // Routes are not saved: anyone on the way sets out again from where they stand.
        foreach (Person person in state.People.Where(person => person.At < 0 && person.Goal >= 0))
        {
            person.Goal = -1;
        }

        Started?.Invoke();
    }
}
