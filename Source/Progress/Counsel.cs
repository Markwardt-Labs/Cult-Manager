namespace Markwardt.CultManager;

/// <summary>
/// Tells a new player what to do when something stands idle, stuck or slow.
/// </summary>
internal interface ICounsel
{
    /// <summary>
    /// Gets the most pressing thing worth saying, or null when all is going along, the player is past needing it
    /// or has turned hints off.
    /// </summary>
    string? Now { get; }
}

/// <inheritdoc />
internal sealed class Counsel(IGameSession session, IGameClock clock, IDuties duties, IDutyRules rules, IDutyCatalog catalog, IFlock flock, IRecruiting recruiting, ICourtship courtship, IGuide guide, IUnlocks unlocks, IPreferenceStore preferences) : ICounsel
{
    private readonly int lastStage = 12;
    private readonly int watched = 50;

    /// <inheritdoc />
    public string? Now
        => !preferences.Current.Hints || session.State.Finished || session.State.Cult.Stage > lastStage ? null
            : Held() ?? Unpaid() ?? Hunted() ?? Idle() ?? IdleFollowers() ?? Waiting();

    // That the prophet is held, and for how long, is said beside the buttons already.
    private string? Held()
    {
        Person prophet = session.State.Prophet;
        bool held = prophet.JailedUntil > session.State.Minutes || prophet.HurtUntil > session.State.Minutes;
        return held && clock.Speed < clock.Fastest ? "Press 3 to hurry the time away." : null;
    }

    // Rounds look after themselves; an order given by hand waits for its money until somebody earns it.
    private string? Unpaid()
    {
        Person prophet = session.State.Prophet;
        return prophet is { Doing: DutyKind kind, Rounds: false } && rules.Obstacle(prophet) is not null
            && rules.Uses(kind, prophet.Approach).ContainsKey(Goods.Money) && rules.Short(kind, prophet.Approach) is not null
            ? "No money to spare for this. Press Beg, then take it up again."
            : null;
    }

    private string? Hunted()
        => session.State.Cult.Heat >= watched && session.State.People.Any(person => person.Doing is DutyKind kind && catalog.Get(kind).Heat > 0)
            ? "Police attention is high. Call off the crime (Duties) and let it cool."
            : null;

    // Somebody walking where they were sent is not at a loose end.
    private string? Idle()
    {
        Person prophet = session.State.Prophet;
        if (prophet.Doing is not null || prophet.Rounds || prophet.IsMoving || !flock.Free(prophet))
        {
            return null;
        }

        int stage = session.State.Cult.Stage;
        if (stage == 1)
        {
            return "Press Beg below to earn your first money.";
        }

        if (duties.Ready is [Person ready, ..] && courtship.Listed.Count == 0)
        {
            return rules.Short(DutyKind.Rite) is null
                ? $"{ready.Name} is ready for rites: see Prospects (P)."
                : $"{ready.Name} is ready for rites. Beg for candle money first.";
        }

        List<Person> met = [.. session.State.People.Where(person => person.Known && !person.IsProphet && !person.IsFollower && !person.Gone)];
        // Nothing to do about a stranger who is not there.
        bool somebody = guide.Stranger() is not null;
        if (stage == 2)
        {
            return !somebody ? "Nobody new is about just now. Beg meanwhile, or press 3 to hurry time."
                : met.Count > 0 ? "Nobody open enough yet. Find someone else to talk to."
                : "Press \"Find someone to talk to\" below, then Talk.";
        }

        if (somebody && flock.Count < flock.Capacity && !met.Any(person => recruiting.Reluctance(person) is null))
        {
            return "Nobody you have met will listen yet. Find someone to talk to.";
        }

        return "You are idle. Press an objective above, or Beg.";
    }

    private string? IdleFollowers()
    {
        if (!unlocks.Has(Feature.Duties))
        {
            return null;
        }

        int idle = session.State.Followers.Count(person => person.Doing is null && !person.Rounds && flock.Free(person));
        return idle == 0 ? null
            : idle == 1 ? "A follower has nothing to do. Open Duties (U)."
            : $"{idle} followers have nothing to do. Open Duties (U).";
    }

    private string? Waiting()
    {
        Person prophet = session.State.Prophet;
        if (prophet.Doing is null || !flock.Free(prophet))
        {
            return null;
        }

        // Only what time alone will mend.
        if (prophet.Labor.Idle is not null && !prophet.Rounds)
        {
            return clock.Speed < clock.Fastest ? "Press 3 to hurry the wait along." : null;
        }

        return session.State.Cult.Stage <= 2 && clock.Speed == 1 ? "Time is slow at normal speed: press 2 or 3 to hurry it." : null;
    }
}
