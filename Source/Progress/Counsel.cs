namespace Markwardt.CultManager;

/// <summary>
/// Points out to a new player what stands idle or stuck.
/// </summary>
internal interface ICounsel
{
    /// <summary>
    /// Gets the most pressing thing worth saying, as a few words and what to do about it, or null when all is going
    /// along, the player is past needing it or has turned hints off.
    /// </summary>
    (string Words, string About)? Now { get; }
}

/// <inheritdoc />
internal sealed class Counsel(IGameSession session, IDuties duties, IDutyRules rules, IDutyCatalog catalog, IFlock flock, IRecruiting recruiting, IUnlocks unlocks, IPreferenceStore preferences) : ICounsel
{
    private readonly int lastLevel = 5;
    private readonly int watched = 50;

    /// <inheritdoc />
    public (string Words, string About)? Now
        => !preferences.Current.Hints || session.State.Finished || session.State.Cult.ReputationLevel > lastLevel ? null
            : Unpaid() ?? Hunted() ?? Idle() ?? IdleFollowers();

    // An order waits for its funds until somebody earns it.
    private (string Words, string About)? Unpaid()
    {
        Person prophet = session.State.Prophet;
        return prophet is { Doing: DutyKind kind } && rules.Obstacle(prophet) is not null
            && rules.Uses(kind, prophet.Approach).ContainsKey(Goods.Funds) && rules.Short(kind, prophet.Approach) is not null
            ? ($"No {Icon.Funds.Glyph} for this", "Press Beg, then take it up again.")
            : null;
    }

    private (string Words, string About)? Hunted()
        => session.State.Cult.Heat >= watched && session.State.People.Any(person => person.Doing is DutyKind kind && catalog.Get(kind).Heat > 0)
            ? ($"{Icon.Heat.Glyph} is high", "Call off the crime (Duties) and let it cool.")
            : null;

    // Somebody walking where they were sent is not at a loose end.
    private (string Words, string About)? Idle()
    {
        Person prophet = session.State.Prophet;
        if (prophet.Doing is not null || prophet.IsMoving || !flock.Free(prophet))
        {
            return null;
        }

        string idle = "You are idle";
        if (session.State.Cult.ReputationLevel == 1)
        {
            return (idle, "Search the Trash, below, to build reputation, or Beg.");
        }

        if (duties.Ready is [Person ready, ..])
        {
            return ($"{ready.Name} is ready for rites", rules.Short(DutyKind.Rite) is null ? "See Prospects (P)." : $"Beg for candle {Icon.Funds.Glyph} first.");
        }

        List<Person> met = [.. session.State.People.Where(person => person.Known && !person.IsProphet && !person.IsFollower && !person.Gone)];
        // Nothing to say of the bins once they have told all they can.
        bool somebody = rules.Unfound(DutyKind.Dig).Count > 0;
        if (somebody && met.Count == 0)
        {
            return ("Nobody found yet", "Search the Trash, below.");
        }

        if (somebody && flock.Count < flock.Capacity && !met.Any(person => recruiting.Reluctance(person) is null))
        {
            return ("Nobody you know will listen", "Search the Trash for more.");
        }

        return (idle, "Pick a way to earn reputation at the top left, or Beg.");
    }

    private (string Words, string About)? IdleFollowers()
    {
        if (!unlocks.Has(Feature.Duties))
        {
            return null;
        }

        int idle = session.State.Followers.Count(person => person.Doing is null && !person.Rounds && flock.Free(person));
        return idle == 0 ? null : (idle == 1 ? "A follower is idle" : $"{idle} followers are idle", "Give them work on Duties (U).");
    }
}
