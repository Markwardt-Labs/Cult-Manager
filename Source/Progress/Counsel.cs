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
    private readonly double wearied = 180;
    private readonly DutyKind[] investigations = [DutyKind.AskAround, DutyKind.StakeOut, DutyKind.Dig];

    /// <inheritdoc />
    public (string Words, string About)? Now
        => !preferences.Current.Hints || session.State.Finished || session.State.Cult.ReputationLevel > lastLevel ? null
            : Unpaid() ?? Hunted() ?? Idle() ?? Begging() ?? IdleFollowers();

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

    // Begging pays every hour but earns no reputation, which a new player may never learn by themselves.
    private (string Words, string About)? Begging()
        => session.State.Cult.ReputationLevel == 1 && session.State.Prophet is { Doing: DutyKind.Beg } prophet && prophet.Labor.Worked >= wearied
            ? ("Begging earns no reputation", "Search Trash, below, to find people out.")
            : null;

    // The best way of finding people out that is learned and still has somebody to find.
    private DutyDefinition? Search()
        => investigations.Select(catalog.Get).FirstOrDefault(duty => duty.ReputationLevel <= session.State.Cult.ReputationLevel && rules.Unfound(duty.Kind).Count > 0);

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
            return (idle, "Search Trash, below, to build reputation, or Beg.");
        }

        List<Person> met = [.. session.State.People.Where(person => person.Known && !person.IsProphet && !person.IsFollower && !person.Gone)];
        if (flock.Count >= flock.Capacity && met.FirstOrDefault(person => person.Confidence >= recruiting.Trust && recruiting.Reluctance(person) is null) is Person waiting)
        {
            return ($"{waiting.Name} would join, but there is no room", flock.Remedy);
        }

        if (duties.Ready is [Person ready, ..])
        {
            return ($"{ready.Name} is ready for rites", rules.Short(DutyKind.Rite) is null ? "See Prospects (P)." : $"Beg for candle {Icon.Funds.Glyph} first.");
        }

        // Nothing to say of finding people once every way learned has told all it can.
        DutyDefinition? search = Search();
        if (search is not null && met.Count == 0)
        {
            return ("Nobody found yet", search.Kind == DutyKind.Dig ? "Search Trash, below." : $"Try {search.Name}, on Duties (U).");
        }

        if (search is not null && flock.Count < flock.Capacity && !met.Any(person => recruiting.Reluctance(person) is null))
        {
            return ("Nobody you know will listen", search.Kind == DutyKind.Dig ? "Search Trash for more." : $"Try {search.Name}, on Duties (U), for more.");
        }

        if (met.Where(person => recruiting.Reluctance(person) is null && person.Confidence < recruiting.Trust).MaxBy(person => person.Confidence) is Person willing)
        {
            return ($"{willing.Name} will hear you", "Click them, or Prospects (P), to talk or treat.");
        }

        return IdleFollowers() ?? (idle, "Pick a way to earn reputation at the top left, or Beg.");
    }

    private (string Words, string About)? IdleFollowers()
    {
        if (!unlocks.Has(Feature.Duties))
        {
            return null;
        }

        int idle = session.State.Followers.Count(person => person.Doing is null && !person.Rounds && !person.Entourage && flock.Free(person));
        return idle == 0 ? null : (idle == 1 ? "A follower is idle" : $"{idle} followers are idle", "Give them work on Duties (U).");
    }
}
