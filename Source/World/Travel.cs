namespace Markwardt.CultManager;

/// <summary>
/// Journeys between the places that have a map of their own: the valley and the city. Whoever the prophet has
/// called to his side goes with him, and the rest keep to the place they were in until he is back.
/// </summary>
internal interface ITravel
{
    /// <summary>
    /// Raised once a journey is made and another place is the one in play, so that what shows it can be built again.
    /// </summary>
    event Action? Arrived;

    /// <summary>
    /// Gets whether the roads out of the valley are open: they are once the valley is taken.
    /// </summary>
    bool Open { get; }

    /// <summary>
    /// Gets how many followers would go along now.
    /// </summary>
    int Party { get; }

    /// <summary>
    /// Tells why a journey cannot be made now.
    /// </summary>
    /// <param name="destination">Where to.</param>
    /// <returns>The reason, or null.</returns>
    string? Refusal(Destination destination);

    /// <summary>
    /// Takes the prophet and his party to another place, which is then the one in play.
    /// </summary>
    /// <param name="destination">Where to.</param>
    void Go(Destination destination);
}

/// <inheritdoc />
internal sealed class Travel(IGameSession session, IAtlas atlas, ICityPlanner cityPlanner, IPopulationBuilder population, ISanctumCatalog sanctums, IFlock flock, IBattlefield battlefield, INewsFeed news, ISignals signals) : ITravel
{
    private readonly int cityStart = 3;
    private readonly JsonSerializerOptions copying = new();

    /// <inheritdoc />
    public event Action? Arrived;

    /// <inheritdoc />
    public bool Open => session.State.Locale == Locale.City || session.State.Finished || session.State.Elsewhere.Count > 0;

    /// <inheritdoc />
    public int Party => Followers().Count;

    /// <inheritdoc />
    public string? Refusal(Destination destination)
    {
        GameState state = session.State;
        if (!Open)
        {
            return "The roads out of the valley are not yours yet.";
        }

        Waypoint waypoint = atlas.Get(destination);
        if (waypoint.Kind is not (WaypointKind.Home or WaypointKind.City))
        {
            return "There is no road you could drive there in a day.";
        }

        if (LocaleOf(destination) == state.Locale)
        {
            return "You are already here.";
        }

        if (battlefield.Current is not null)
        {
            return "A fight is raging.";
        }

        return flock.Free(state.Prophet) ? null : "You are busy.";
    }

    /// <inheritdoc />
    public void Go(Destination destination)
    {
        if (Refusal(destination) is not null)
        {
            return;
        }

        GameState from = session.State;
        Locale target = LocaleOf(destination);
        GameState to = from.Elsewhere.FirstOrDefault(other => other.Locale == target) ?? Found(from, target);
        List<Person> party = Followers();
        to.Cult.Carry(from.Cult);
        to.Identity = from.Identity;
        to.Minutes = from.Minutes + (atlas.Get(destination).Hours * 60);
        Standing(from.Prophet, to.Prophet);
        TownMap map = session.MapOf(target);
        Site landing = map.Base(to.Cult.SanctumLevel);
        int room = Math.Max(0, sanctums.Get(to.Cult.SanctumLevel).Capacity - to.Followers.Count());
        foreach (Person member in party.Take(room))
        {
            Carry(member, from, to, landing);
        }

        Arrive(to.Prophet, landing);
        to.Prophet.Doing = null;
        to.Prophet.Mission = 0;
        to.Prophet.Entourage = false;
        session.Switch(to);
        news.Post(target == Locale.City ? $"You reach the city after {atlas.Get(destination).Hours} hours on the road{(party.Count > 0 ? $", with {Math.Min(party.Count, room)} of the faithful" : string.Empty)}." : $"You are home in Pine Valley after {atlas.Get(destination).Hours} hours on the road.", Tone.Omen);
        signals.Play(Cue.Stage);
        Arrived?.Invoke();
    }

    private Locale LocaleOf(Destination destination)
        => destination == Destination.City ? Locale.City : Locale.Valley;

    // Whoever is with him and free to go.
    private List<Person> Followers()
        => [.. session.State.Followers.Where(person => person.Entourage && flock.Free(person) && !person.Away).OrderBy(person => person.Id)];

    // The city is founded when it is first reached: its people, its districts, and a lot for the cult to start on.
    private GameState Found(GameState from, Locale target)
    {
        TownMap map = session.MapOf(target);
        GameState city = new()
        {
            Id = from.Id,
            Seed = from.Seed,
            Locale = target,
            Wariness = from.Wariness,
            Identity = from.Identity,
            Minutes = from.Minutes,
            Unwelcomed = true,
            People = population.Populate(map, from.Seed),
        };
        city.Cult.SanctumLevel = cityStart;
        if (from.Conquest.Districts.Count == 0)
        {
            from.Conquest.Districts = [.. cityPlanner.Districts.Select(plan => new DistrictState { Owner = plan.Held })];
        }

        Site hall = map.Base(cityStart);
        city.Prophet.Home = hall.Id;
        return city;
    }

    private void Standing(Person from, Person to)
    {
        to.Name = from.Name;
        to.Look = from.Look;
        to.Skills = [.. from.Skills];
        to.Experience = from.Experience;
        to.Rank = from.Rank;
        to.Rewarded = from.Rewarded;
        to.Loyalty = from.Loyalty;
    }

    // Somebody who goes becomes a record of themselves in the place they left, which nothing there looks at, and
    // a follower in the place they reach, who is the same one they were the last time they were there.
    private void Carry(Person member, GameState from, GameState to, Site landing)
    {
        Person? twin = member.Twin >= 0 && member.Twin < to.People.Count ? to.People[member.Twin] : null;
        if (twin is null)
        {
            twin = JsonSerializer.Deserialize<Person>(JsonSerializer.SerializeToUtf8Bytes(member, copying))!;
            twin.Id = to.People.Count;
            twin.Home = landing.Id;
            twin.Work = -1;
            twin.Owns = -1;
            twin.Spouse = -1;
            twin.Wealth = 2;
            twin.Labor = new();
            to.People.Add(twin);
        }
        else
        {
            Standing(member, twin);
            twin.Experience = member.Experience;
        }

        twin.Twin = member.Id;
        member.Twin = twin.Id;
        twin.IsFollower = true;
        twin.Away = false;
        twin.Gone = false;
        twin.Entourage = true;
        Arrive(twin, landing);
        member.Away = true;
        member.IsFollower = false;
        member.Gone = true;
        member.Entourage = false;
        member.Doing = null;
        member.Goal = -1;
    }

    private void Arrive(Person person, Site landing)
    {
        person.Position = landing.Entrance.Center;
        person.Path.Clear();
        person.At = -1;
        person.Goal = -1;
        person.Bound = null;
        person.Activity = Activity.Waiting;
        person.Mission = 0;
        person.Doing = null;
        person.Subject = -1;
        person.Post = -1;
        person.Attending = false;
        person.JailedUntil = 0;
        person.HurtUntil = 0;
    }
}
