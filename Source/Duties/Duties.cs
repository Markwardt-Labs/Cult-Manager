namespace Markwardt.CultManager;

/// <summary>
/// Who is at what: things the prophet and followers keep at until told otherwise.
/// </summary>
internal interface IDuties
{
    /// <summary>
    /// Gets the general duties learned at the present stage, the most lately learned first.
    /// </summary>
    IReadOnlyList<DutyKind> Offered { get; }

    /// <summary>
    /// Gets the ways of winning trust learned at the present stage.
    /// </summary>
    IReadOnlyList<ApproachDefinition> Approaches { get; }

    /// <summary>
    /// Gets the townsfolk who could sit through rites now and have nobody holding them.
    /// </summary>
    IReadOnlyList<Person> Ready { get; }

    /// <summary>
    /// Gets how many followers have no duty.
    /// </summary>
    int Idle { get; }

    /// <summary>
    /// Gets who is working on somebody.
    /// </summary>
    /// <param name="subject">The person worked on.</param>
    /// <returns>The prophet or follower, or null.</returns>
    Person? Worker(int subject);

    /// <summary>
    /// Gets who has a duty.
    /// </summary>
    /// <param name="kind">Which.</param>
    /// <returns>Them.</returns>
    IReadOnlyList<Person> Doing(DutyKind kind);

    /// <summary>
    /// Tells why somebody cannot be given a duty.
    /// </summary>
    /// <param name="worker">The prophet or a follower.</param>
    /// <param name="kind">The duty.</param>
    /// <param name="subject">Who it is about, or -1.</param>
    /// <param name="approach">How their trust is to be won, where it is that.</param>
    /// <returns>The reason, or null.</returns>
    string? Refusal(Person worker, DutyKind kind, int subject = -1, Approach approach = Approach.Talk);

    /// <summary>
    /// Gives somebody a duty in place of any they had.
    /// </summary>
    /// <param name="worker">The prophet or a follower.</param>
    /// <param name="kind">The duty.</param>
    /// <param name="subject">Who it is about, or -1.</param>
    /// <param name="approach">How their trust is to be won, where it is that.</param>
    /// <param name="post">The place to do it at, or -1 to let them choose.</param>
    /// <returns>Why not, or null if they have it.</returns>
    string? Assign(Person worker, DutyKind kind, int subject = -1, Approach approach = Approach.Talk, int post = -1);

    /// <summary>
    /// Moves somebody on their rounds to their next work, without a sound and without ending the rounds.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <param name="kind">The duty.</param>
    /// <param name="subject">Who it is about, or -1.</param>
    /// <param name="approach">How their trust is to be won, where it is that.</param>
    /// <returns>Why not, or null if they have it.</returns>
    string? Continue(Person worker, DutyKind kind, int subject = -1, Approach approach = Approach.Talk);

    /// <summary>
    /// Takes somebody's duty away at the player's word, which also ends any rounds.
    /// </summary>
    /// <param name="worker">Who.</param>
    void Stop(Person worker);

    /// <summary>
    /// Ends work that has run its course, leaving any rounds to go on.
    /// </summary>
    /// <param name="worker">Who.</param>
    void Conclude(Person worker);

    /// <summary>
    /// Picks who would best take a duty: somebody with nothing to do before somebody busy.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="subject">Who it is about, or -1.</param>
    /// <param name="approach">How their trust is to be won, where it is that.</param>
    /// <returns>Them, or null if nobody can.</returns>
    Person? Best(DutyKind kind, int subject = -1, Approach approach = Approach.Talk);

    /// <summary>
    /// Gives a duty to one more follower who has none.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <returns>Why not, or null if somebody took it up.</returns>
    string? Add(DutyKind kind);

    /// <summary>
    /// Takes a duty from one follower who has it.
    /// </summary>
    /// <param name="kind">The duty.</param>
    void Remove(DutyKind kind);

    /// <summary>
    /// Gives a duty to every follower who has none.
    /// </summary>
    /// <param name="kind">The duty.</param>
    void AssignRest(DutyKind kind);

    /// <summary>
    /// Takes every follower's duty away.
    /// </summary>
    void StopAll();

    /// <summary>
    /// Gets what somebody's duty is, in words.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <returns>The words, or null if they have none.</returns>
    string? Words(Person worker);

    /// <summary>
    /// Tells why somebody with a duty is not getting on with it.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <returns>The reason, or null if they are or have none.</returns>
    string? Waiting(Person worker);

    /// <summary>
    /// Tells that somebody with a duty is in bed. Unlike what holds a duty up, it is part of every day.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <returns>The words, or null if they are up, held up or have no duty.</returns>
    string? Resting(Person worker);

    /// <summary>
    /// Gets everybody whose duty is using and bringing at its rate day by day: free, with the means, and not waiting
    /// on somebody who cannot be had. Those in bed for the night are among them.
    /// </summary>
    IReadOnlyList<Person> Working { get; }

    /// <summary>
    /// Gets what every duty under way together brings in an hour awake, less what it uses up.
    /// </summary>
    /// <returns>The amounts that are not nothing.</returns>
    IReadOnlyDictionary<Goods, double> Hourly();

    /// <summary>
    /// Gets the police attention every duty together draws in a day.
    /// </summary>
    /// <returns>The attention.</returns>
    double Notice();

    /// <summary>
    /// In the evening reports what the day's duties brought.
    /// </summary>
    /// <param name="hour">The hour that began.</param>
    void Hour(int hour);
}

/// <inheritdoc />
internal sealed class Duties(IGameSession session, IDutyCatalog catalog, IDutyRules rules, IFlock flock, IRecruiting recruiting, INeeds needs, INewsFeed news, ISignals signals) : IDuties
{
    private readonly int reportHour = 22;
    private readonly string unfound = "Find out about them first.";

    /// <inheritdoc />
    public IReadOnlyList<DutyKind> Offered
        => [.. catalog.All.Where(duty => !duty.ForPerson && duty.ReputationLevel <= session.State.Cult.ReputationLevel).OrderByDescending(duty => duty.ReputationLevel).Select(duty => duty.Kind)];

    /// <inheritdoc />
    public IReadOnlyList<ApproachDefinition> Approaches
        => [.. catalog.Approaches.Where(approach => approach.ReputationLevel <= session.State.Cult.ReputationLevel)];

    /// <inheritdoc />
    public IReadOnlyList<Person> Ready
        => catalog.Get(DutyKind.Rite).ReputationLevel > session.State.Cult.ReputationLevel
            ? []
            : [.. session.State.People.Where(person => !person.IsFollower && !person.IsProphet && person.Known && Worker(person.Id) is null
                && person.JailedUntil <= session.State.Minutes && person.HurtUntil <= session.State.Minutes
                && person.Confidence >= recruiting.Trust && RiteRefusal(person) is null)];

    /// <inheritdoc />
    public int Idle => session.State.Followers.Count(Idling);

    /// <inheritdoc />
    public IReadOnlyList<Person> Working
        => [.. session.State.People.Where(person => person.Doing is not null && flock.Free(person) && rules.Obstacle(person) is null && person.Labor.Idle is null)];

    /// <inheritdoc />
    public Person? Worker(int subject)
        => session.State.People.FirstOrDefault(person => person.Subject == subject && person.Doing is DutyKind kind && catalog.Get(kind).ForPerson);

    /// <inheritdoc />
    public IReadOnlyList<Person> Doing(DutyKind kind)
        => [.. session.State.People.Where(person => person.Doing == kind)];

    /// <inheritdoc />
    public string? Refusal(Person worker, DutyKind kind, int subject = -1, Approach approach = Approach.Talk)
    {
        if (!worker.IsFollower && !worker.IsProphet)
        {
            return "Not one of yours.";
        }

        DutyDefinition duty = catalog.Get(kind);
        if (session.State.Cult.ReputationLevel < duty.ReputationLevel)
        {
            return "Not yet learned.";
        }

        if (rules.Unfit(worker, kind) is string unfit)
        {
            return unfit;
        }

        if (!duty.ForPerson)
        {
            return rules.Places(kind).Count == 0 ? "There is nowhere to do it." : rules.Barren(kind);
        }

        if (subject < 0)
        {
            return "Click a person in town.";
        }

        Person target = session.State.People[subject];
        if (Unavailable(target) is string unavailable)
        {
            return unavailable;
        }

        if (Worker(subject) is Person other && other != worker)
        {
            return other.IsProphet ? "You are already at work on them." : $"{other.Name} is already at work on them.";
        }

        return Unwilling(target, kind, approach);
    }

    /// <inheritdoc />
    public string? Assign(Person worker, DutyKind kind, int subject = -1, Approach approach = Approach.Talk, int post = -1)
    {
        if ((Refusal(worker, kind, subject, approach) ?? (post >= 0 ? rules.Barren(kind, post) : null)) is string refusal)
        {
            return refusal;
        }

        if (!catalog.Get(kind).ForPerson)
        {
            subject = -1;
        }

        if (worker.Doing == kind && worker.Subject == subject && worker.Approach == approach && worker.Post == post)
        {
            worker.Rounds = false;
            return null;
        }

        // An order given by hand takes them off their rounds.
        Stop(worker);
        Take(worker, kind, subject, approach, post);
        signals.Play(Cue.Click);
        return null;
    }

    /// <inheritdoc />
    public string? Continue(Person worker, DutyKind kind, int subject = -1, Approach approach = Approach.Talk)
    {
        if (Refusal(worker, kind, subject, approach) is string refusal)
        {
            return refusal;
        }

        if (!catalog.Get(kind).ForPerson)
        {
            subject = -1;
        }

        if (worker.Doing != kind || worker.Subject != subject || worker.Approach != approach)
        {
            Conclude(worker);
            Take(worker, kind, subject, approach, -1);
        }

        return null;
    }

    /// <inheritdoc />
    public void Stop(Person worker)
    {
        worker.Rounds = false;
        Conclude(worker);
    }

    /// <inheritdoc />
    public void Conclude(Person worker)
    {
        if (worker.Doing is null)
        {
            return;
        }

        worker.Doing = null;
        worker.Subject = -1;
        worker.Approach = Approach.Talk;
        worker.Post = -1;
        worker.Labor = new();
        if (worker.Mission != 0)
        {
            return;
        }

        // Followers pick their day back up; the prophet stays where they were left.
        if (worker.IsProphet)
        {
            // Somebody in a cell or a sickbed stays shown as such.
            worker.Activity = worker.Activity is Activity.Jailed or Activity.Recovering ? worker.Activity : Activity.Waiting;
        }
        else
        {
            worker.Goal = worker.At >= 0 && !worker.IsMoving ? worker.At : -1;
        }
    }

    /// <inheritdoc />
    public Person? Best(DutyKind kind, int subject = -1, Approach approach = Approach.Talk)
    {
        DutyDefinition duty = catalog.Get(kind);
        GameState state = session.State;
        Person? holder = null;
        // What stands against the subject stands against everybody, so it is asked once rather than of each in turn.
        if (duty.ForPerson)
        {
            if (subject < 0 || (Unavailable(state.People[subject]) ?? Unwilling(state.People[subject], kind, approach)) is not null)
            {
                return null;
            }

            holder = Worker(subject);
        }
        else if (rules.Places(kind).Count == 0)
        {
            return null;
        }

        if (state.Cult.ReputationLevel < duty.ReputationLevel)
        {
            return null;
        }

        // Winning people goes to the prophet first; errands go to followers, leaving the prophet free.
        return state.People
            .Where(person => (person.IsFollower || person.IsProphet) && person.JailedUntil <= state.Minutes && person.HurtUntil <= state.Minutes)
            .Where(person => (holder is null || holder == person) && rules.Unfit(person, kind) is null)
            // Whoever is away could not start on it until they are back.
            .OrderByDescending(flock.Free)
            .ThenByDescending(person => person.Doing is null)
            .ThenBy(person => person.Doing is DutyKind other && catalog.Get(other).ForPerson)
            .ThenByDescending(person => person.IsProphet == duty.ForPerson)
            .ThenByDescending(person => person.Level(duty.Skill))
            .FirstOrDefault();
    }

    /// <inheritdoc />
    public string? Add(DutyKind kind)
    {
        Person? free = session.State.Followers
            .Where(person => Idling(person) && Refusal(person, kind) is null)
            .OrderByDescending(flock.Free)
            .ThenByDescending(person => person.Level(catalog.Get(kind).Skill))
            .FirstOrDefault();
        return free is not null ? Assign(free, kind)
            : session.State.Followers.FirstOrDefault(Idling) is Person idle ? Refusal(idle, kind)
            : "No follower is idle.";
    }

    /// <inheritdoc />
    public void Remove(DutyKind kind)
    {
        Person? least = session.State.Followers
            .Where(person => person.Doing == kind)
            .OrderBy(person => person.Rounds)
            .ThenBy(flock.Free)
            .ThenBy(person => person.Level(catalog.Get(kind).Skill))
            .FirstOrDefault();
        if (least is not null)
        {
            Stop(least);
        }
    }

    /// <inheritdoc />
    public void AssignRest(DutyKind kind)
    {
        foreach (Person person in session.State.Followers.Where(Idling).ToList())
        {
            Assign(person, kind);
        }
    }

    /// <inheritdoc />
    public void StopAll()
    {
        foreach (Person person in session.State.Followers.ToList())
        {
            Stop(person);
        }
    }

    /// <inheritdoc />
    public string? Words(Person worker)
    {
        if (worker.Doing is not DutyKind kind)
        {
            return null;
        }

        DutyDefinition duty = catalog.Get(kind);
        if (!duty.ForPerson)
        {
            return duty.Doing;
        }

        string name = session.State.People[worker.Subject].Name;
        return kind == DutyKind.Rite ? $"Holding rites for {name}" : $"{duty.Doing} {name} ({catalog.Get(worker.Approach).Name.ToLowerInvariant()})";
    }

    /// <inheritdoc />
    public string? Waiting(Person worker)
    {
        if (worker.Doing is not DutyKind kind)
        {
            return null;
        }

        if (worker.Mission != 0)
        {
            return "Away on a mission.";
        }

        if (worker.JailedUntil > session.State.Minutes)
        {
            return "In a cell.";
        }

        if (worker.HurtUntil > session.State.Minutes)
        {
            return "Recovering.";
        }

        if (rules.Obstacle(worker) is string obstacle)
        {
            return obstacle;
        }

        return worker.Labor.Idle;
    }

    /// <inheritdoc />
    public string? Resting(Person worker)
        => worker.Doing is not null && rules.Asleep(worker) && Waiting(worker) is null ? $"Asleep until {worker.Rises / 60:00}:{worker.Rises % 60:00}." : null;

    /// <inheritdoc />
    public IReadOnlyDictionary<Goods, double> Hourly()
    {
        Dictionary<Goods, double> totals = [];
        foreach (Person person in Working)
        {
            DutyKind kind = person.Doing!.Value;
            if (!catalog.Get(kind).ForPerson)
            {
                foreach ((Goods good, double amount) in rules.Yields(kind, person))
                {
                    totals[good] = totals.GetValueOrDefault(good) + (amount * rules.Pace);
                }
            }

            foreach ((Goods good, double amount) in rules.Uses(kind, person.Approach))
            {
                totals[good] = totals.GetValueOrDefault(good) - (amount * rules.Pace);
            }
        }

        return totals.Where(total => Math.Abs(total.Value) >= 0.05).ToDictionary(total => total.Key, total => total.Value);
    }

    /// <inheritdoc />
    public double Notice()
        => Working.Sum(person => catalog.Get(person.Doing!.Value).Heat) * session.State.Wariness.Notice * 24;

    /// <inheritdoc />
    public void Hour(int hour)
    {
        DutyTake take = session.State.DutyTake;
        if (hour != reportHour)
        {
            return;
        }

        List<string> brought = [];
        if (take.Funds > 0)
        {
            brought.Add(take.Funds.AsFunds);
        }

        if (take.Supplies > 0)
        {
            brought.Add($"{take.Supplies}{Icon.Supplies.Glyph}");
        }

        if (take.Pamphlets > 0)
        {
            brought.Add($"{take.Pamphlets}{Icon.Pamphlets.Glyph}");
        }

        if (take.Essence > 0)
        {
            brought.Add($"{take.Essence}{Icon.Essence.Glyph}");
        }

        if (brought.Count > 0)
        {
            news.Post($"The day's duties brought {string.Join(", ", brought)}.", Tone.Good);
            session.State.DutyTake = new();
        }
    }

    // Somebody on their rounds with nobody to see is not at a loose end.
    private bool Idling(Person person)
        => person.Doing is null && !person.Rounds;

    private void Take(Person worker, DutyKind kind, int subject, Approach approach, int post)
    {
        worker.Doing = kind;
        worker.Subject = subject;
        worker.Approach = approach;
        worker.Post = post;
    }

    // What keeps anybody at all from seeing to them just now.
    private string? Unavailable(Person target)
        => target.IsProphet || target.IsFollower ? "Already yours."
            : target.Gone || target.JailedUntil > session.State.Minutes ? "They are occupied just now."
            : target.HurtUntil > session.State.Minutes ? "They are laid up."
            : null;

    private string? Unwilling(Person target, DutyKind kind, Approach approach)
        => kind == DutyKind.Rite ? RiteRefusal(target) : TrustRefusal(target, approach);

    private string? TrustRefusal(Person target, Approach approach)
    {
        ApproachDefinition way = catalog.Get(approach);
        if (session.State.Cult.ReputationLevel < way.ReputationLevel)
        {
            return "Not yet learned.";
        }

        // Without knowing anything about somebody there is no telling what to say to them.
        if (!target.Known)
        {
            return unfound;
        }

        if (recruiting.Reluctance(target) is string reluctance && target.Confidence >= recruiting.Doubtful)
        {
            return reluctance;
        }

        if (target.Confidence >= recruiting.Trust)
        {
            return "They already trust you completely.";
        }

        return approach == Approach.Talk && target.Confidence >= needs.Chatter(target) ? "Talk will take you no further. Bring a gift." : null;
    }

    private string? RiteRefusal(Person target)
    {
        if (!target.Known)
        {
            return unfound;
        }

        if (recruiting.Reluctance(target) is string reluctance)
        {
            return reluctance;
        }

        if (target.Confidence < recruiting.Trust)
        {
            return $"They must trust you completely first ({(int)target.Confidence} of {recruiting.Trust}%).";
        }

        return flock.Count >= flock.Capacity ? $"No room for another. {flock.Remedy}" : null;
    }
}
