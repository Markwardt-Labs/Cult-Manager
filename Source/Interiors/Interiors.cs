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
    {
        Site place = session.Town.Sites[site];
        int level = session.State.Cult.SanctumLevel;
        // Those who are gone still count, so that nobody else is moved about for it.
        List<Person> residents = [.. session.State.People.Where(person => person.Home == site && !person.IsProphet)];
        List<int> lodgers = [.. residents.Select(person => person.Id)];
        Dictionary<int, int> couples = residents.Where(person => person.Spouse >= 0).ToDictionary(person => person.Id, person => person.Spouse);
        int home = session.Town.Sites.Count(other => other.Kind == place.Kind && other.Id < place.Id);
        return planner.Plan(place.Type, level, session.Town.Base(level).Id == site && !place.Type.Outdoor, lodgers, couples, home, session.State.Seed, session.State.Cult.Upgrades);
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
}
