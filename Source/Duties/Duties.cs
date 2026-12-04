namespace Markwardt.CultManager;

/// <summary>
/// Work that followers take up by themselves, day after day.
/// </summary>
internal interface IDuties
{
    /// <summary>
    /// Gets the work that can be made a duty at the present stage, or nothing before duties are learned.
    /// </summary>
    IReadOnlyList<MissionKind> Offered { get; }

    /// <summary>
    /// Gives a follower a duty, or takes it away. Anything they are already out doing is finished first.
    /// </summary>
    /// <param name="person">The follower.</param>
    /// <param name="duty">The work, or null for none.</param>
    void Assign(Person person, MissionKind? duty);

    /// <summary>
    /// Gives the same duty to every follower who has none.
    /// </summary>
    /// <param name="duty">The work.</param>
    void AssignRest(MissionKind duty);

    /// <summary>
    /// Takes every duty away.
    /// </summary>
    void StandDown();

    /// <summary>
    /// Tells why somebody with a duty is not out doing it.
    /// </summary>
    /// <param name="person">The follower.</param>
    /// <returns>The reason, or null if there is no duty or they are busy with something.</returns>
    string? Waiting(Person person);

    /// <summary>
    /// Sends out whoever is due, and in the evening reports what the day's duties brought.
    /// </summary>
    /// <param name="hour">The hour that began.</param>
    void Hour(int hour);
}

/// <inheritdoc />
internal sealed class Duties(IGameSession session, IMissionCatalog catalog, IMissionBoard board, IFlock flock, ICrowds crowds, IUnlocks unlocks, IDailyRound daily, IJournal journal) : IDuties
{
    private readonly MissionKind[] suitable = [MissionKind.Beg, MissionKind.Dig, MissionKind.OddJobs, MissionKind.Pamphlets, MissionKind.Print, MissionKind.DoorKnocking, MissionKind.Scavenge];
    private readonly int firstHour = 8;
    private readonly int lastHour = 17;
    private readonly int reportHour = 22;
    private readonly int enoughPamphlets = 60;

    /// <inheritdoc />
    public IReadOnlyList<MissionKind> Offered
        => unlocks.Has(Feature.Duties) ? [.. suitable.Where(kind => catalog.Get(kind).Stage <= session.State.Cult.Stage)] : [];

    /// <inheritdoc />
    public void Assign(Person person, MissionKind? duty)
    {
        if (!person.IsFollower || (duty is MissionKind asked && !Offered.Contains(asked)))
        {
            return;
        }

        person.Duty = duty;
        person.DutyResumes = 0;
        if (Daytime(session.State.Clock / 60))
        {
            Start(person);
        }
    }

    /// <inheritdoc />
    public void AssignRest(MissionKind duty)
    {
        foreach (Person person in session.State.Followers.Where(person => person.Duty is null).ToList())
        {
            Assign(person, duty);
        }
    }

    /// <inheritdoc />
    public void StandDown()
    {
        foreach (Person person in session.State.People)
        {
            person.Duty = null;
        }
    }

    /// <inheritdoc />
    public string? Waiting(Person person)
    {
        if (person.Duty is not MissionKind duty || !flock.Free(person))
        {
            return null;
        }

        // Duties are taken up on the hour, so it is the next one that counts.
        if (!Daytime((session.State.Clock / 60) + 1))
        {
            return "Resting until morning.";
        }

        if (person.DutyResumes > session.State.Minutes)
        {
            return "Resting a while.";
        }

        return Obstacle(duty) ?? (Destination(duty, person) is null ? "There is nowhere to do it just now." : "Setting out on the hour.");
    }

    /// <inheritdoc />
    public void Hour(int hour)
    {
        if (Daytime(hour))
        {
            foreach (Person person in session.State.Followers.Where(person => person.Duty is not null).ToList())
            {
                Start(person);
            }
        }
        else if (hour == reportHour)
        {
            Report();
        }
    }

    private bool Daytime(int hour)
        => hour >= firstHour && hour <= lastHour;

    private void Start(Person person)
    {
        if (person.Duty is MissionKind duty && flock.Free(person) && person.DutyResumes <= session.State.Minutes
            && Obstacle(duty) is null && Destination(duty, person) is Site site)
        {
            board.Launch(duty, site.Id, -1, [person.Id], true);
        }
    }

    // A duty never spends what the cult would miss: money kept back for rent, or paper nobody needs.
    private string? Obstacle(MissionKind duty)
    {
        CultState cult = session.State.Cult;
        if (duty == MissionKind.Print)
        {
            if (cult.Pamphlets >= enoughPamphlets)
            {
                return "There are pamphlets enough.";
            }

            if (session.State.Missions.Any(mission => mission.Kind == MissionKind.Print))
            {
                return "Somebody is already printing.";
            }

            if (cult.Money - board.Cost(duty) < daily.Forecast().Upkeep)
            {
                return "The money is being kept for the rent.";
            }
        }

        return board.Refusal(duty);
    }

    // Paper and knocking go where the people are; other work goes to the nearest place for it.
    private Site? Destination(MissionKind duty, Person person)
    {
        IEnumerable<Site> places = board.Targets(duty).OrderBy(site => site.Entrance.Center.DistanceSquaredTo(person.Position));
        if (duty is not (MissionKind.Pamphlets or MissionKind.DoorKnocking))
        {
            return places.FirstOrDefault();
        }

        return places
            .Select(site => (Site: site, Listeners: crowds.Inside(site.Id).Count(other => !other.IsFollower && !other.IsProphet)))
            .Where(place => place.Listeners > 0)
            .OrderByDescending(place => place.Listeners)
            .Select(place => place.Site)
            .FirstOrDefault();
    }

    private void Report()
    {
        DutyTake take = session.State.DutyTake;
        if (take.Errands == 0)
        {
            return;
        }

        List<string> brought = [];
        if (take.Money > 0)
        {
            brought.Add($"${take.Money}");
        }

        if (take.Supplies > 0)
        {
            brought.Add(take.Supplies == 1 ? "1 supply" : $"{take.Supplies} supplies");
        }

        if (take.Pamphlets > 0)
        {
            brought.Add($"{take.Pamphlets} pamphlets printed");
        }

        string result = brought.Count > 0 ? string.Join(", ", brought) : "nothing to count";
        journal.Write($"The day's duties ({take.Errands} {(take.Errands == 1 ? "errand" : "errands")}): {result}.", Tone.Good);
        session.State.DutyTake = new();
    }
}
