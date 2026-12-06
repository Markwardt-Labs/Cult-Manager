namespace Markwardt.CultManager;

/// <summary>
/// Answers which buildings can be seen into, and who is in them.
/// </summary>
internal interface IInteriors
{
    /// <summary>
    /// Tells whether a place has an inside to look at.
    /// </summary>
    /// <param name="site">The place, or -1.</param>
    /// <returns>Whether it is a building standing.</returns>
    bool Enterable(int site);

    /// <summary>
    /// Lays out the inside of a building as things stand, with a room for each who lives there.
    /// </summary>
    /// <param name="site">The building.</param>
    /// <returns>The inside.</returns>
    BuildingPlan Plan(int site);

    /// <summary>
    /// Tells whether the inside of a building, as things stand, has been laid out already, so that asking for it costs nothing.
    /// </summary>
    /// <param name="site">The building.</param>
    /// <returns>Whether <see cref="Plan"/> answers at once.</returns>
    bool Ready(int site);

    /// <summary>
    /// Lays out the inside of a building as things stand on another thread, so that <see cref="Plan"/> answers at once afterwards.
    /// </summary>
    /// <param name="site">The building.</param>
    /// <param name="cancellation">Gives up waiting for it.</param>
    /// <returns>A task that ends when the inside is laid out.</returns>
    Task Prepare(int site, CancellationToken cancellation = default);

    /// <summary>
    /// Finds the building somebody is inside.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The building, or -1 when they are out of doors or nowhere.</returns>
    int Containing(Person person);

    /// <summary>
    /// Gets who is inside a building.
    /// </summary>
    /// <param name="site">The building.</param>
    /// <returns>Those in it.</returns>
    IEnumerable<Person> Occupants(int site);
}

/// <inheritdoc />
internal sealed class Interiors(IGameSession session, IBattlefield battlefield, IInteriorPlanner planner) : IInteriors
{
    // Below this rung of the prophet's homes the cult's own lot holds nothing to walk into.
    private readonly int firstHouse = 3;
    private readonly Dictionary<int, (string Key, Lazy<BuildingPlan> Plan)> laid = [];

    /// <inheritdoc />
    public bool Enterable(int site)
    {
        if (site < 0 || site >= session.Town.Sites.Count)
        {
            return false;
        }

        Site place = session.Town.Sites[site];
        return !place.Type.Outdoor && place.Kind != SiteKind.Tent && (place.Kind != SiteKind.Headquarters || session.State.Cult.SanctumLevel >= firstHouse);
    }

    /// <inheritdoc />
    public BuildingPlan Plan(int site)
        => Laying(site).Plan.Value;

    /// <inheritdoc />
    public bool Ready(int site)
        => Laying(site).Plan.IsValueCreated;

    /// <inheritdoc />
    public Task Prepare(int site, CancellationToken cancellation = default)
    {
        Lazy<BuildingPlan> plan = Laying(site).Plan;
        return plan.IsValueCreated ? Task.CompletedTask : Task.Run(() => plan.Value, cancellation);
    }

    /// <inheritdoc />
    public int Containing(Person person)
    {
        if (person.Gone || !Enterable(person.At))
        {
            return -1;
        }

        if (person.JailedUntil > session.State.Minutes)
        {
            return person.At;
        }

        bool outside = person.IsMoving || person.Outside || person.Activity == Activity.Patrolling || battlefield.Current?.Fighters.Any(fighter => fighter.Person == person.Id) == true;
        return outside ? -1 : person.At;
    }

    /// <inheritdoc />
    public IEnumerable<Person> Occupants(int site)
        => session.State.People.Where(person => person.At == site && Containing(person) == site);

    // Everything the inside depends on is gathered here, on the calling thread, so that the laying out itself touches no state of the game.
    private (string Key, Lazy<BuildingPlan> Plan) Laying(int site)
    {
        Site place = session.Town.Sites[site];
        int level = session.State.Cult.SanctumLevel;
        // Those who are gone still count, so that nobody else is moved about for it.
        List<Person> residents = [.. session.State.People.Where(person => person.Home == site && !person.IsProphet)];
        List<int> lodgers = [.. residents.Select(person => person.Id)];
        Dictionary<int, int> couples = residents.Where(person => person.Spouse >= 0).ToDictionary(person => person.Id, person => person.Spouse);
        int home = session.Town.Sites.Count(other => other.Kind == place.Kind && other.Id < place.Id);
        bool seat = session.Town.Base(level).Id == site && !place.Type.Outdoor;
        List<Upgrade> upgrades = [.. session.State.Cult.Upgrades.Order()];
        int seed = session.State.Seed;
        string key = $"{level}/{seat}/{home}/{seed}/{string.Join(',', lodgers)}/{string.Join(',', couples.Select(pair => $"{pair.Key}:{pair.Value}"))}/{string.Join(',', upgrades)}";
        lock (laid)
        {
            if (!laid.TryGetValue(site, out (string Key, Lazy<BuildingPlan> Plan) known) || known.Key != key)
            {
                known = (key, new Lazy<BuildingPlan>(() => planner.Plan(place.Type, level, seat, lodgers, couples, home, seed, upgrades)));
                laid[site] = known;
            }

            return known;
        }
    }
}
