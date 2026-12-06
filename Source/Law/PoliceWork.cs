namespace Markwardt.CultManager;

/// <summary>
/// How the police answer the heat the cult draws: investigations, arrests and raids.
/// </summary>
internal interface IPoliceWork
{
    /// <summary>
    /// Gets the day of the next evening a raid could come if the heat stays high, or null while there is no home to raid.
    /// </summary>
    int? NextRaid { get; }

    /// <summary>
    /// Gets the police attention at which detectives begin making arrests.
    /// </summary>
    int Watchful { get; }

    /// <summary>
    /// Gets the police attention at which raids can come.
    /// </summary>
    int Raiding { get; }

    /// <summary>
    /// Gets the hour of the evening a raid comes.
    /// </summary>
    int RaidHour { get; }

    /// <summary>
    /// Gets how much police attention a raid, fought off or not, cools.
    /// </summary>
    int Cooled { get; }

    /// <summary>
    /// Gets the share of the cult's funds a raid seizes, 0 to 1.
    /// </summary>
    double Seized { get; }

    /// <summary>
    /// Says so, once, when the heat rises to where arrests begin or raids can come.
    /// </summary>
    void Watch();

    /// <summary>
    /// Weighs the day's heat at midnight.
    /// </summary>
    void Midnight();

    /// <summary>
    /// Decides whether to raid.
    /// </summary>
    /// <param name="hour">The hour that began.</param>
    void Hour(int hour);
}

/// <inheritdoc />
internal sealed class PoliceWork : IPoliceWork
{
    private readonly IGameSession session;
    private readonly IUnlocks unlocks;
    private readonly IFlock flock;
    private readonly IBattlefield battlefield;
    private readonly INewsFeed news;
    private readonly ISignals signals;
    private readonly IDice dice;
    private GameState? watched;
    private double warmth;

    /// <summary>
    /// Initializes a new instance of the <see cref="PoliceWork"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="unlocks">What the player has been shown.</param>
    /// <param name="flock">Followers.</param>
    /// <param name="battlefield">Fights.</param>
    /// <param name="news">News.</param>
    /// <param name="signals">Sights and sounds.</param>
    /// <param name="dice">Chance.</param>
    public PoliceWork(IGameSession session, IUnlocks unlocks, IFlock flock, IBattlefield battlefield, INewsFeed news, ISignals signals, IDice dice)
    {
        this.session = session;
        this.unlocks = unlocks;
        this.flock = flock;
        this.battlefield = battlefield;
        this.news = news;
        this.signals = signals;
        this.dice = dice;
        battlefield.Ended += Fought;
    }

    /// <inheritdoc />
    public int Watchful { get; } = 50;

    /// <inheritdoc />
    public int Raiding { get; } = 75;

    /// <inheritdoc />
    public int RaidHour { get; } = 21;

    /// <inheritdoc />
    public int Cooled { get; } = 35;

    /// <inheritdoc />
    public double Seized { get; } = 0.25;

    /// <inheritdoc />
    public int? NextRaid
    {
        get
        {
            GameState state = session.State;
            int evening = state.Clock < RaidHour * 60 ? state.Day : state.Day + 1;
            return state.Cult.SanctumLevel < 1 ? null : Math.Max(evening, Math.Max(state.Cult.LastRaidDay + 2, state.Cult.RaidsHeldTo));
        }
    }

    /// <inheritdoc />
    public void Watch()
    {
        CultState cult = session.State.Cult;
        double before = warmth;
        warmth = cult.Heat;
        // A game just begun or loaded is not told what it already knows, and nothing is said of what is not yet shown.
        bool fresh = watched != session.State;
        watched = session.State;
        if (fresh || !unlocks.Has(Feature.Heat))
        {
            return;
        }

        if (before < Raiding && warmth >= Raiding && cult.SanctumLevel >= 1)
        {
            news.Post($"{Icon.Heat.Glyph} is dangerously high. The police can raid your home at {RaidHour}:00.", Tone.Bad, site: session.Town.Base(cult.SanctumLevel).Id);
        }
        else if (before < Watchful && warmth >= Watchful)
        {
            news.Post($"{Icon.Heat.Glyph} is high enough for detectives to start making arrests.", Tone.Bad);
        }
        else
        {
            return;
        }

        signals.Play(Cue.Failure);
        signals.Alarm();
    }

    /// <inheritdoc />
    public void Midnight()
    {
        GameState state = session.State;
        if (state.Cult.Heat >= 50 && dice.Chance(0.5))
        {
            List<Person> suspects = [.. state.Followers.Where(flock.Free)];
            if (suspects.Count > 0)
            {
                news.Post("Detectives have been asking about your people.", Tone.Bad);
                flock.Jail(suspects[dice.Range(0, suspects.Count - 1)], 2);
            }
        }
    }

    /// <inheritdoc />
    public void Hour(int hour)
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        if (hour != RaidHour || cult.Heat < Raiding || cult.SanctumLevel < 1 || state.Day - cult.LastRaidDay < 2 || state.Day < cult.RaidsHeldTo || battlefield.Current is not null)
        {
            return;
        }

        cult.LastRaidDay = state.Day;
        signals.Play(Cue.Siren);
        List<int> defenders = [.. state.People.Where(person => flock.Free(person)).OrderByDescending(person => person.Level(Skill.Muscle)).Take(12).Select(person => person.Id)];
        if (cult.Relics.Contains(Relic.BlackCodex) && defenders.Count > 0)
        {
            int sanctum = session.Town.Base(cult.SanctumLevel).Id;
            int sidelined = state.Followers.Count(person => !defenders.Contains(person.Id));
            news.Post($"The police are raiding your home! {defenders.Count} stand ready{(sidelined > 0 ? $", {sidelined} cannot fight" : string.Empty)}.", Tone.Bad, site: sanctum);
            foreach (int id in defenders)
            {
                // Everyone able runs to the door.
                state.People[id].Position = session.Town.Sites[sanctum].Entrance.Center;
                state.People[id].Path.Clear();
                state.People[id].Goal = -1;
                state.People[id].At = -1;
            }

            battlefield.Start(0, sanctum, defenders, 6, cult.ReputationLevel >= 11 ? 2 : 0);
            return;
        }

        if (cult.Relics.Contains(Relic.BlackCodex))
        {
            news.Post("Nobody is free to stand against the raid.", Tone.Bad);
        }

        Seize(2);
    }

    private void Fought(Skirmish skirmish, bool won)
    {
        if (skirmish.Mission != 0)
        {
            return;
        }

        if (won)
        {
            session.State.Cult.Heat = Math.Max(0, session.State.Cult.Heat - Cooled);
        }
        else
        {
            Seize(0);
        }
    }

    private void Seize(int arrests)
    {
        CultState cult = session.State.Cult;
        int taken = (int)(cult.Funds * Seized);
        cult.Funds -= taken;
        cult.Heat = Math.Max(0, cult.Heat - Cooled);
        string found = taken > 0 ? $"seize {taken.AsFunds}" : $"find no {Icon.Funds.Glyph} to take";
        news.Post($"The police search your home and {found}.", Tone.Bad, site: session.Town.Base(cult.SanctumLevel).Id);
        signals.Alarm();
        foreach (Person person in session.State.Followers.Where(flock.Free).OrderBy(_ => dice.Roll()).Take(arrests).ToList())
        {
            flock.Jail(person, 2);
        }
    }
}
