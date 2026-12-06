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
    /// <param name="identity">The cult the player made, or null for the plain one.</param>
    /// <param name="wariness">How readily the town grows suspicious.</param>
    void New(int seed, CultIdentity? identity = null, Wariness wariness = Wariness.Ordinary);

    /// <summary>
    /// Takes up a saved game.
    /// </summary>
    /// <param name="state">The saved state.</param>
    void Restore(GameState state);

    /// <summary>
    /// Gives the game under way a new name and look for its cult and prophet.
    /// </summary>
    /// <param name="identity">What was asked for; it is made fit for use first.</param>
    void Adopt(CultIdentity identity);
}

/// <inheritdoc />
internal sealed class GameSession(ITownPlanner planner, IPopulationBuilder population, IIdentityCatalog identities) : IGameSession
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
    public void New(int seed, CultIdentity? identity = null, Wariness wariness = Wariness.Ordinary)
    {
        town = planner.Plan(seed);
        state = new GameState { Id = Guid.NewGuid().ToString("N"), Seed = seed, Wariness = wariness, People = population.Populate(town, seed), Unwelcomed = true };
        Site park = town.Base(0);
        state.Prophet.Position = park.Entrance.Center;
        state.Prophet.At = park.Id;
        state.Prophet.Goal = park.Id;
        state.Prophet.Activity = Activity.Waiting;
        Adopt(identity ?? new());
        Started?.Invoke();
    }

    /// <inheritdoc />
    public void Restore(GameState state)
    {
        town = planner.Plan(state.Seed);
        this.state = state;
        state.Identity = Dressed(identities.Settle(state.Identity ?? new()));
        StepClear(state);
        // Routes are not saved: anyone on the way sets out again from where they stand.
        foreach (Person person in state.People.Where(person => person.At < 0))
        {
            // Missions send their own people again, and would not if they still seemed bound for the place.
            person.Resuming = person.Bound is not null && person.Mission == 0;
            if (!person.Resuming)
            {
                person.Goal = -1;
            }
        }

        Started?.Invoke();
    }

    /// <inheritdoc />
    public void Adopt(CultIdentity identity)
    {
        CultIdentity settled = Dressed(identities.Settle(identity));
        State.Identity = settled;
        State.Prophet.Name = settled.Prophet;
        State.Prophet.Look = settled.Look(settled.Outfit!.Value);
        foreach (Fighter fighter in State.Skirmishes.SelectMany(skirmish => skirmish.Fighters).Where(fighter => fighter.Person == State.Prophet.Id))
        {
            fighter.Look = State.Prophet.Look;
        }
    }

    // A save may have somebody, or the place they work from, where something is solid: all but those on a bench
    // step out of it, and such a place is chosen afresh.
    private void StepClear(GameState saved)
    {
        HashSet<GridCell> benches = [.. Town.Props.Where(prop => prop.Kind == PropKind.Bench).Select(prop => prop.Cell)];
        foreach (Person person in saved.People)
        {
            if (!benches.Contains(GridCell.At(person.Position)))
            {
                person.Position = Town.Nearest(person.Position);
            }

            if (person.Labor.PostSite >= 0 && !Town.Walkable(GridCell.At(new Vector2(person.Labor.PostX, person.Labor.PostY))))
            {
                person.Labor.PostSite = -1;
            }
        }
    }

    // No choice, or one not yet earned, gives the best there is: what a game saved without a choice wore.
    private CultIdentity Dressed(CultIdentity identity)
    {
        IReadOnlyList<ProphetOutfit> earned = identities.Outfits(State.Cult);
        return identity.Outfit is ProphetOutfit chosen && earned.Contains(chosen) ? identity : identity with { Outfit = earned[^1] };
    }
}
