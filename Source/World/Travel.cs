namespace Markwardt.CultManager;

/// <summary>
/// The places that have a map of their own, the valley and the city: which one is looked at, and journeys between them.
/// Looking at a place and going there are separate. The prophet is in one place at a time, with those of the faithful
/// who are Acolytes or High Priests and stand at his side; everybody else keeps to the place they were in.
/// </summary>
internal interface ITravel
{
    /// <summary>
    /// Raised once another place is the one in play, after a journey or a change of view, so that what shows it can be built again.
    /// </summary>
    event Action? Arrived;

    /// <summary>
    /// Gets whether the roads out of the valley are open: they are once the town is taken.
    /// </summary>
    bool Open { get; }

    /// <summary>
    /// Gets how many followers would go along now.
    /// </summary>
    int Party { get; }

    /// <summary>
    /// Tells whether the prophet is in a place, which need not be the one looked at.
    /// </summary>
    /// <param name="destination">The place.</param>
    /// <returns>Whether he is there.</returns>
    bool Present(Destination destination);

    /// <summary>
    /// Tells why a place cannot be looked at now.
    /// </summary>
    /// <param name="destination">The place.</param>
    /// <returns>The reason, or null.</returns>
    string? ViewRefusal(Destination destination);

    /// <summary>
    /// Makes another place the one in play without sending anybody there.
    /// </summary>
    /// <param name="destination">The place.</param>
    void View(Destination destination);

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
internal sealed class Travel(IGameSession session, IAtlas atlas, ICityPlanner cityPlanner, IPopulationBuilder population, ISanctumCatalog sanctums, IReputationCatalog levels, IReputation reputation, INewsFeed news, ISignals signals, IBattlefield battlefield) : ITravel
{
    private readonly JsonSerializerOptions copying = new();

    /// <inheritdoc />
    public event Action? Arrived;

    /// <inheritdoc />
    public bool Open => session.State.Level > levels.Valley || session.State.Locale == Locale.City || session.State.Elsewhere.Count > 0;

    /// <inheritdoc />
    public int Party => Followers(ProphetState()).Count;

    /// <inheritdoc />
    public bool Present(Destination destination)
        => StateOf(LocaleOf(destination)) is GameState place && !place.Prophet.Away;

    /// <inheritdoc />
    public string? ViewRefusal(Destination destination)
    {
        if (!Open)
        {
            return "The roads out of the valley are not yours yet.";
        }

        if (atlas.Get(destination).Kind is not (WaypointKind.Home or WaypointKind.City))
        {
            return "There is no map of that place.";
        }

        if (LocaleOf(destination) == session.State.Locale)
        {
            return "You are already looking at it.";
        }

        return battlefield.Current is not null ? "A fight is raging." : null;
    }

    /// <inheritdoc />
    public void View(Destination destination)
    {
        if (ViewRefusal(destination) is not null)
        {
            return;
        }

        GameState from = session.State;
        GameState to = StateOf(LocaleOf(destination)) ?? Found(from, LocaleOf(destination));
        to.Cult.Carry(from.Cult);
        if (to.Locale == Locale.City)
        {
            to.Cult.Housing = Housing(StateOf(Locale.Valley) ?? from);
        }

        to.Minutes = from.Minutes;
        session.Switch(to);
        Arrived?.Invoke();
    }

    /// <inheritdoc />
    public string? Refusal(Destination destination)
    {
        if (!Open)
        {
            return "The roads out of the valley are not yours yet.";
        }

        if (atlas.Get(destination).Kind is not (WaypointKind.Home or WaypointKind.City))
        {
            return "There is no road you could drive there in a day.";
        }

        if (Present(destination))
        {
            return "You are already here.";
        }

        if (battlefield.Current is not null)
        {
            return "A fight is raging.";
        }

        GameState from = ProphetState();
        return Free(from, from.Prophet) ? null : "You are busy.";
    }

    /// <inheritdoc />
    public void Go(Destination destination)
    {
        if (Refusal(destination) is not null)
        {
            return;
        }

        GameState viewed = session.State;
        GameState from = ProphetState();
        Locale target = LocaleOf(destination);
        GameState to = StateOf(target) ?? Found(viewed, target);
        List<Person> party = Followers(from);
        if (to != viewed)
        {
            to.Cult.Carry(viewed.Cult);
        }

        if (target == Locale.City)
        {
            to.Cult.Housing = Housing(StateOf(Locale.Valley) ?? from);
        }

        to.Minutes = viewed.Minutes + (atlas.Get(destination).Hours * 60);
        if (from != viewed)
        {
            from.Minutes = to.Minutes;
        }

        Standing(from.Prophet, to.Prophet);
        TownMap map = session.MapOf(target);
        Site landing = map.Base(to.Cult.SanctumLevel);
        int room = Math.Max(0, Housing(to) - to.Followers.Count());
        foreach (Person member in party.Take(room))
        {
            Carry(member, from, to, landing);
        }

        from.Prophet.Away = true;
        from.Prophet.Gone = true;
        from.Prophet.Mission = 0;
        from.Prophet.Entourage = false;
        to.Prophet.Away = false;
        to.Prophet.Gone = false;
        Arrive(to.Prophet, landing);
        to.Prophet.Doing = null;
        to.Prophet.Mission = 0;
        to.Prophet.Entourage = false;
        if (to != viewed)
        {
            session.Switch(to);
        }

        news.Post(target == Locale.City ? $"You reach the city after {atlas.Get(destination).Hours} hours on the road{(party.Count > 0 ? $", with {Math.Min(party.Count, room)} of the faithful" : string.Empty)}." : $"You are home in Pine Valley after {atlas.Get(destination).Hours} hours on the road.", Tone.Omen);
        signals.Play(Cue.Stage);
        if (target == Locale.City)
        {
            reputation.Earn(Deed.Journey, session.State.Prophet);
            session.State.Cult.Tally(Counter.Journeys);
        }

        Arrived?.Invoke();
    }

    private GameState? StateOf(Locale locale)
        => session.State.Locale == locale ? session.State : session.State.Elsewhere.FirstOrDefault(other => other.Locale == locale);

    private GameState ProphetState()
        => session.State.Prophet.Away ? session.State.Elsewhere.FirstOrDefault(other => !other.Prophet.Away) ?? session.State : session.State;

    private int Housing(GameState place)
        => place.Locale == Locale.City ? place.Cult.Housing : sanctums.Get(place.Cult.SanctumLevel).Capacity + (place.Cult.Upgrades.Contains(Upgrade.Dormitory) ? 8 : 0);

    private bool Free(GameState place, Person person)
        => !person.Gone && person.Mission == 0 && person.JailedUntil <= place.Minutes && person.HurtUntil <= place.Minutes
            && !place.Skirmishes.Any(skirmish => skirmish.Fighters.Any(fighter => fighter.Person == person.Id));

    private Locale LocaleOf(Destination destination)
        => destination == Destination.City ? Locale.City : Locale.Valley;

    // Whoever is with him and free to go, of those who may: the Acolytes and High Priests.
    private List<Person> Followers(GameState place)
        => [.. place.Followers.Where(person => person.Rank >= Rank.Acolyte && person.Entourage && Free(place, person) && !person.Away).OrderBy(person => person.Id)];

    // The city is founded when it is first looked at or reached: its people and its districts, and no home of the cult's.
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
        city.Prophet.Away = true;
        city.Prophet.Gone = true;
        if (from.Conquest.Districts.Count == 0)
        {
            from.Conquest.Districts = [.. cityPlanner.Districts.Select(plan => new DistrictState { Owner = plan.Held })];
        }

        city.Prophet.Home = map.Base(0).Id;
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
