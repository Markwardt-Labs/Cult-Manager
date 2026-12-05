namespace Markwardt.CultManager;

/// <summary>
/// The real rules wired together without any scene, with dice that repeat.
/// </summary>
internal sealed class GameRig
{
    private readonly ServiceProvider provider;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameRig"/> class with a new game.
    /// </summary>
    /// <param name="seed">The seed of the town and the dice.</param>
    /// <param name="dice">Dice to use in place of the seeded ones.</param>
    public GameRig(int seed = 1234, IDice? dice = null)
    {
        ServiceCollection services = new();
        foreach (Type type in typeof(GameRig).Assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false, IsNested: false, IsGenericType: false, Namespace: "Markwardt.CultManager" } && !type.IsAssignableTo(typeof(GodotObject))))
        {
            Type? contract = type.GetInterfaces().FirstOrDefault(candidate => candidate.Name == $"I{type.Name}");
            if (contract is not null && type != typeof(Shelf))
            {
                services.AddSingleton(contract, type);
            }
        }

        services.AddSingleton(new PreferenceOptions { Path = Path.Combine(Path.GetTempPath(), $"cult-preferences-{Guid.NewGuid():N}.json") });
        services.AddSingleton(new SaveOptions { Path = Path.Combine(Path.GetTempPath(), $"cult-{Guid.NewGuid():N}.json") });
        services.AddSingleton<IDice>(dice ?? new SeededDice(seed));
        provider = services.BuildServiceProvider();
        Get<INewsFeed>().Posted += News.Add;
        Session.New(seed);
    }

    /// <summary>Gets everything that has been news, oldest first.</summary>
    public List<NewsItem> News { get; } = [];

    /// <summary>Gets the game.</summary>
    public IGameSession Session => Get<IGameSession>();

    /// <summary>Gets the state.</summary>
    public GameState State => Session.State;

    /// <summary>Gets the cult.</summary>
    public CultState Cult => Session.State.Cult;

    /// <summary>
    /// Gets a service.
    /// </summary>
    /// <typeparam name="T">The service.</typeparam>
    /// <returns>It.</returns>
    public T Get<T>()
        where T : notnull
        => provider.GetRequiredService<T>();

    /// <summary>
    /// Takes somebody at work on another, and that other, to where they meet without waiting for the walk.
    /// </summary>
    /// <param name="worker">Who is at work on them.</param>
    /// <param name="subject">Who is being won over.</param>
    public void Meet(Person worker, Person subject)
    {
        Get<IMeetings>().Gather(worker, subject);
        foreach (Person person in new[] { worker, subject })
        {
            person.Position = person.Path.Count > 0 ? person.Path.Last() : person.Position;
            person.Path.Clear();
            person.At = person.Goal;
        }
    }

    /// <summary>
    /// Runs the simulation for some game time.
    /// </summary>
    /// <param name="minutes">Game minutes.</param>
    public void Run(double minutes)
    {
        ISimulation simulation = Get<ISimulation>();
        IGameClock clock = Get<IGameClock>();
        double until = State.Minutes + minutes;
        // A fight slows time down, so the loop is bounded by ticks too.
        for (int tick = 0; State.Minutes < until && tick < 100000; tick++)
        {
            // Set afresh each time, since trouble slows the game.
            clock.Speed = clock.Fastest;
            simulation.Tick(0.1);
        }
    }
}
