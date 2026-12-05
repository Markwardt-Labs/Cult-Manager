namespace Markwardt.CultManager;

/// <summary>
/// The list of people lined up to be won over, and those who work down it: each is seen to with whatever step
/// they are ready for, passing over whoever cannot be seen just now.
/// </summary>
internal interface ICourtship
{
    /// <summary>
    /// Gets those on the list, in the order they are to be seen to.
    /// </summary>
    IReadOnlyList<Person> Listed { get; }

    /// <summary>
    /// Tells why somebody cannot be put on the list.
    /// </summary>
    /// <param name="subject">Who.</param>
    /// <returns>The reason, or null.</returns>
    string? Refusal(Person subject);

    /// <summary>
    /// Puts somebody at the end of the list.
    /// </summary>
    /// <param name="subject">Who.</param>
    void Add(Person subject);

    /// <summary>
    /// Takes somebody off the list.
    /// </summary>
    /// <param name="subject">Who.</param>
    void Remove(Person subject);

    /// <summary>
    /// Moves somebody on the list sooner or later.
    /// </summary>
    /// <param name="subject">Who.</param>
    /// <param name="places">How many places, below nothing for sooner.</param>
    void Move(Person subject, int places);

    /// <summary>
    /// Gets the people not yet listed who are the furthest along and the easiest to move.
    /// </summary>
    /// <param name="most">How many at most.</param>
    /// <returns>Them, the likeliest first.</returns>
    IReadOnlyList<Person> Likeliest(int most);

    /// <summary>
    /// Tells why somebody cannot work down the list.
    /// </summary>
    /// <param name="worker">The prophet or a follower.</param>
    /// <returns>The reason, or null.</returns>
    string? RoundsRefusal(Person worker);

    /// <summary>
    /// Sends somebody down the list. Whatever general duty they had, or begging, fills the time between visits.
    /// </summary>
    /// <param name="worker">The prophet or an Acolyte.</param>
    /// <returns>Why not, or null if they have set about it.</returns>
    string? Begin(Person worker);

    /// <summary>
    /// Takes somebody off their rounds, leaving them at whatever they are doing now.
    /// </summary>
    /// <param name="worker">Who.</param>
    void End(Person worker);

    /// <summary>
    /// Says where somebody on the list stands: who is seeing to them, what comes next or why they must wait.
    /// </summary>
    /// <param name="subject">Who.</param>
    /// <returns>The words.</returns>
    string Standing(Person subject);

    /// <summary>
    /// Says how somebody's rounds are going.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <returns>The words, or null if they are not working down the list.</returns>
    string? Words(Person worker);

    /// <summary>
    /// Moves everybody on their rounds on to what is next.
    /// </summary>
    void Update();
}

/// <inheritdoc />
internal sealed class Courtship(IGameSession session, IDutyCatalog catalog, IDuties duties, IDutyRules rules, IFlock flock, IRecruiting recruiting, INeeds needs, ICircles circles, ITimetable timetable, IMeetings meetings, IDailyRound daily, IJournal journal, ISignals signals) : ICourtship
{
    // Nobody is sought out who has to leave again almost at once.
    private readonly double notice = 45;
    private readonly double candles = 2;
    // How many hours of a treat must be spare for it to be given, so that the list never empties the purse.
    private readonly double hours = 3;
    private readonly double presentHours = 5;
    private readonly double lavishHours = 10;
    private readonly int grand = 3;

    /// <inheritdoc />
    public IReadOnlyList<Person> Listed
        => [.. session.State.Cult.Listed.Select(id => session.State.People[id]).Where(person => !person.IsFollower && !person.Gone)];

    /// <inheritdoc />
    public string? Refusal(Person subject)
        => subject.IsProphet || subject.IsFollower ? "Already yours." : subject.Gone ? "They are gone." : null;

    /// <inheritdoc />
    public void Add(Person subject)
    {
        if (Refusal(subject) is null && !session.State.Cult.Listed.Contains(subject.Id))
        {
            session.State.Cult.Listed.Add(subject.Id);
            signals.Play(Cue.Click);
        }
    }

    /// <inheritdoc />
    public void Remove(Person subject)
    {
        if (session.State.Cult.Listed.Remove(subject.Id))
        {
            signals.Play(Cue.Click);
        }
    }

    /// <inheritdoc />
    public void Move(Person subject, int places)
    {
        List<int> listed = session.State.Cult.Listed;
        int from = listed.IndexOf(subject.Id);
        int to = from < 0 ? from : Math.Clamp(from + places, 0, listed.Count - 1);
        if (to == from)
        {
            return;
        }

        listed.RemoveAt(from);
        listed.Insert(to, subject.Id);
        signals.Play(Cue.Click);
    }

    /// <inheritdoc />
    public IReadOnlyList<Person> Likeliest(int most)
        => [.. session.State.People
            .Where(person => person.Known && Refusal(person) is null && recruiting.Reluctance(person) is null && !session.State.Cult.Listed.Contains(person.Id))
            .OrderByDescending(person => person.Brainwash)
            .ThenByDescending(person => person.Confidence)
            .ThenByDescending(circles.Sway)
            .ThenByDescending(person => person.Susceptibility)
            .ThenBy(person => person.Id)
            .Take(most)];

    /// <inheritdoc />
    public string? RoundsRefusal(Person worker)
        => !worker.IsProphet && !worker.IsFollower ? "Not one of yours."
            : session.State.Cult.ReputationLevel < catalog.Get(DutyKind.Befriend).ReputationLevel ? "Not yet learned."
            : !rules.Trusted(worker) ? rules.Unfit(worker, DutyKind.Befriend)
            : Listed.Count == 0 ? "Your list is empty."
            : null;

    /// <inheritdoc />
    public string? Begin(Person worker)
    {
        if (RoundsRefusal(worker) is string refusal)
        {
            return refusal;
        }

        if (!worker.Rounds)
        {
            worker.Fallback = worker.Doing is DutyKind held && !catalog.Get(held).ForPerson ? held : DutyKind.Beg;
            worker.Rounds = true;
        }

        signals.Play(Cue.Click);
        Advance(worker);
        return null;
    }

    /// <inheritdoc />
    public void End(Person worker)
    {
        if (worker.Rounds)
        {
            worker.Rounds = false;
            signals.Play(Cue.Click);
        }
    }

    /// <inheritdoc />
    public string Standing(Person subject)
    {
        if (duties.Worker(subject.Id) is Person worker)
        {
            return worker.IsProphet ? "You are seeing to them." : $"{worker.Name} is seeing to them.";
        }

        // As the prophet would find it, who can do whatever an Acolyte can.
        return Pick(session.State.Prophet, subject, out DutyKind kind, out Approach approach)
            ?? (kind == DutyKind.Rite ? "Ready for rites." : $"Ready for {catalog.Get(approach).Name.ToLowerInvariant()}.");
    }

    /// <inheritdoc />
    public string? Words(Person worker)
    {
        if (!worker.Rounds)
        {
            return null;
        }

        string who = worker.IsProphet ? "your" : "the";
        if (!flock.Free(worker))
        {
            return $"Will go on down {who} list once free.";
        }

        string between = worker.Fallback is DutyKind fallback ? $" Between visits: {catalog.Get(fallback).Doing.ToLowerInvariant()}." : string.Empty;
        bool visiting = worker.Doing is DutyKind kind && catalog.Get(kind).ForPerson;
        return visiting ? $"Working down {who} list.{between}" : $"Working down {who} list: nobody on it can be seen just now.{between}";
    }

    /// <inheritdoc />
    public void Update()
    {
        List<int> listed = session.State.Cult.Listed;
        // Those who have joined, or are no more, have had all there is to give them.
        listed.RemoveAll(id => session.State.People[id] is { IsFollower: true } or { Gone: true });
        foreach (Person worker in session.State.People.Where(person => person.Rounds).ToList())
        {
            Advance(worker);
        }
    }

    private void Advance(Person worker)
    {
        if (!worker.IsProphet && !(worker.IsFollower && rules.Trusted(worker)))
        {
            worker.Rounds = false;
            return;
        }

        // A mission, a cell or a sickbed only holds the rounds up.
        if (!flock.Free(worker))
        {
            Yield(worker);
            return;
        }

        // Whoever is being seen to is finished with first, even once they are off the list.
        if (Keeps(worker))
        {
            return;
        }

        IReadOnlyList<Person> listed = Listed;
        if (listed.Count == 0)
        {
            Conclude(worker);
            return;
        }

        foreach (Person subject in listed)
        {
            if (Pick(worker, subject, out DutyKind kind, out Approach approach) is null && duties.Continue(worker, kind, subject.Id, approach) is null)
            {
                return;
            }
        }

        Rest(worker);
    }

    // Somebody held elsewhere for long leaves whoever they were seeing to for another to take up.
    private void Yield(Person worker)
    {
        double now = session.State.Minutes;
        if (worker.Doing is DutyKind kind && catalog.Get(kind).ForPerson && (worker.Mission != 0 || worker.JailedUntil > now || worker.HurtUntil > now))
        {
            duties.Conclude(worker);
        }
    }

    // Whoever is being seen to is not left for another while the work can go on.
    private bool Keeps(Person worker)
    {
        if (worker.Doing is not DutyKind kind || !catalog.Get(kind).ForPerson)
        {
            return false;
        }

        Person subject = session.State.People[worker.Subject];
        bool sitting = kind == DutyKind.Rite && subject.Attending;
        return subject.JailedUntil <= session.State.Minutes && subject.HurtUntil <= session.State.Minutes && subject.Mission == 0
            && (sitting || timetable.Occupied(subject, session.State.Minutes) is null)
            // A treat is given up for a cheaper one while there is still money left for other things.
            && (kind == DutyKind.Rite || (meetings.Serves(worker.Approach) && Affordable(worker.Approach, subject)))
            && rules.Obstacle(worker) is null;
    }

    // With nobody to see, they fill the time.
    private void Rest(Person worker)
    {
        if (worker.Fallback is DutyKind fallback && (worker.Doing == fallback || duties.Continue(worker, fallback) is null))
        {
            return;
        }

        duties.Conclude(worker);
    }

    private void Conclude(Person worker)
    {
        if (worker.Fallback is DutyKind fallback)
        {
            duties.Continue(worker, fallback);
        }
        else
        {
            duties.Conclude(worker);
        }

        worker.Rounds = false;
        journal.Write(worker.IsProphet ? "There is nobody left on your list." : $"{worker.Name} finds nobody left on the list.", Tone.Plain, worker.Id);
        signals.Complete();
    }

    // What somebody could do about a listed person now, or why nothing.
    private string? Pick(Person worker, Person subject, out DutyKind kind, out Approach approach)
    {
        GameState state = session.State;
        approach = Approach.Talk;
        kind = subject.Known && subject.Confidence >= recruiting.Trust ? DutyKind.Rite : DutyKind.Befriend;
        if (subject.JailedUntil > state.Minutes)
        {
            return "They are in a cell.";
        }

        if (subject.HurtUntil > state.Minutes)
        {
            return "They are laid up.";
        }

        if (subject.Mission != 0)
        {
            return "They are occupied just now.";
        }

        if (duties.Worker(subject.Id) is Person other && other != worker)
        {
            return other.IsProphet ? "You are seeing to them." : $"{other.Name} is seeing to them.";
        }

        if (kind == DutyKind.Rite)
        {
            return duties.Refusal(worker, kind, subject.Id)
                ?? (subject.Attending ? null : Busy(subject))
                ?? (Spare() < candles ? "There is no money for candles." : null);
        }

        bool reluctant = recruiting.Reluctance(subject) is not null;
        if (subject.Known && reluctant && subject.Confidence >= recruiting.Doubtful)
        {
            return recruiting.Reluctance(subject);
        }

        if (Busy(subject) is string busy)
        {
            return busy;
        }

        // Nothing is spent on somebody who could not be moved far by it.
        List<ApproachDefinition> ways = [.. duties.Approaches
            .Where(way => (way.Approach == Approach.Talk || (!reluctant && Affordable(way.Approach, subject))) && meetings.Serves(way.Approach)
                && duties.Refusal(worker, DutyKind.Befriend, subject.Id, way.Approach) is null)
            // What they lack comes first, as it does for whoever reads their page; then whatever goes furthest.
            .OrderByDescending(way => needs.Meets(subject, way.Approach))
            .ThenByDescending(way => way.Strength * needs.Boost(subject, way.Approach))];
        if (ways.Count > 0)
        {
            approach = ways[0].Approach;
            return null;
        }

        return duties.Refusal(worker, DutyKind.Befriend, subject.Id) is not string talk ? "Nowhere is serving at this hour."
            : subject.Known && subject.Confidence >= needs.Chatter(subject) ? "Talk will take them no further, and no gift can be spared just now."
            : talk;
    }

    private string? Busy(Person subject)
        => timetable.Occupied(subject, session.State.Minutes)
            ?? (timetable.Occupied(subject, session.State.Minutes + notice) is null ? null : "They will soon be off to work or bed.");

    private bool Affordable(Approach approach, Person subject)
    {
        double price = rules.Price(approach);
        return price <= 0 || approach switch
        {
            Approach.Coffee or Approach.Meal => Spare() >= price * hours,
            // Dear for what they do, unless it is the very thing somebody lacks.
            Approach.Present => needs.Meets(subject, approach) && Spare() >= price * presentHours,
            // Only an important head is worth so much.
            _ => subject.Tier >= grand && Spare() >= price * lavishHours,
        };
    }

    // What is in hand beyond tonight's bills.
    private double Spare()
        => session.State.Cult.Money - daily.Upkeep;
}
