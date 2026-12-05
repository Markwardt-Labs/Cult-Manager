namespace Markwardt.CultManager;

/// <summary>
/// The depths of the dark magic, the sacrifices that open them, and the ranks the prophet can raise
/// followers to.
/// </summary>
internal interface IDarkArts
{
    /// <summary>
    /// Gets every depth in order.
    /// </summary>
    IReadOnlyList<DarkDepth> Depths { get; }

    /// <summary>
    /// Gets the depth that can be sought next, or null at the bottom.
    /// </summary>
    DarkDepth? Next { get; }

    /// <summary>
    /// Gets why those who could be given are too few for the next depth, whoever were chosen, or null.
    /// </summary>
    string? Shortage { get; }

    /// <summary>
    /// Tells whether somebody can be given to the dark.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>Whether they can.</returns>
    bool Eligible(Person person);

    /// <summary>
    /// Tells why a chosen offering will not do.
    /// </summary>
    /// <param name="victims">The followers chosen.</param>
    /// <returns>The reason, or null.</returns>
    string? Refusal(IReadOnlyList<int> victims);

    /// <summary>
    /// Gives followers to the dark and goes a depth further. They are gone for good.
    /// </summary>
    /// <param name="victims">The followers.</param>
    /// <returns>Whether the offering was taken.</returns>
    bool Offer(IReadOnlyList<int> victims);

    /// <summary>
    /// Gets how many followers of a rank there may be.
    /// </summary>
    /// <param name="rank">The rank.</param>
    /// <returns>The number.</returns>
    int Places(Rank rank);

    /// <summary>
    /// Gets what raising somebody to a rank costs.
    /// </summary>
    /// <param name="rank">The rank.</param>
    /// <returns>The money and essence.</returns>
    (int Money, int Essence) Cost(Rank rank);

    /// <summary>
    /// Tells why a follower cannot be raised.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The reason, or null.</returns>
    string? PromoteRefusal(Person person);

    /// <summary>
    /// Raises a follower one rank, which makes them far more capable.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>Whether they were raised.</returns>
    bool Promote(Person person);

    /// <summary>
    /// Gives the prophet the look and skills their home and their depth have earned them.
    /// </summary>
    void Dress();
}

/// <inheritdoc />
internal sealed class DarkArts(IGameSession session, IJournal journal, ISignals signals) : IDarkArts
{
    private readonly string offeringKey = "Offering";

    /// <inheritdoc />
    public IReadOnlyList<DarkDepth> Depths { get; } =
    [
        new() { Level = 1, Name = "The First Whisper", Offerings = 1, Boon = "New spells: Whisper and Veil. Getting to know a stranger reveals everybody beside them. The prophet grows in every skill." },
        new() { Level = 2, Name = "The Lidless Gaze", Offerings = 2, Boon = "New spells: Hex and Mend. Silver Tongue: trust is won half as fast again. Followers can be raised to Acolyte, who can win people over as you do." },
        new() { Level = 3, Name = "The Hungry Dark", Offerings = 3, Acolytes = 1, Boon = "New spell: Dread. Iron Will: rites take hold half as fast again. Acolytes can be raised to High Priest." },
        new() { Level = 4, Name = "The Herald", Offerings = 5, Acolytes = 2, Boon = "New spell: Call the Shade. The prophet is made terrible, and the stars can be called down." },
    ];

    /// <inheritdoc />
    public DarkDepth? Next => session.State.Cult.DarkLevel < Depths.Count ? Depths[session.State.Cult.DarkLevel] : null;

    /// <inheritdoc />
    public string? Shortage
    {
        get
        {
            if (Next is not DarkDepth next)
            {
                return null;
            }

            List<Person> open = [.. session.State.People.Where(Eligible)];
            return open.Count < next.Offerings ? "Too few of yours can be given. Heads of businesses and officials never are: win more followers."
                : open.Count(person => person.Rank >= Rank.Acolyte) < next.Acolytes ? "Too few of your Acolytes can be given. Raise a follower from the faithful (F)."
                : null;
        }
    }

    /// <inheritdoc />
    public bool Eligible(Person person)
        // Heads of businesses and officials would be missed far too loudly.
        => person.IsFollower && !person.Gone && person.Owns < 0 && person.Role is not (Role.Councillor or Role.Mayor);

    /// <inheritdoc />
    public string? Refusal(IReadOnlyList<int> victims)
    {
        GameState state = session.State;
        if (!state.Cult.Relics.Contains(Relic.BlackCodex))
        {
            return "You do not know the words.";
        }

        if (Next is not DarkDepth next)
        {
            return "There is no deeper.";
        }

        // Each depth needs time to settle before the next can be sought.
        double ready = state.Cult.PowerReady.GetValueOrDefault(offeringKey);
        if (ready > state.Minutes)
        {
            return $"The dark is still feeding. Not before day {(int)(ready / 1440) + 1}.";
        }

        if (victims.Count != next.Offerings)
        {
            return $"Choose {next.Price}.";
        }

        if (!victims.All(id => Eligible(state.People[id])))
        {
            return "Somebody chosen cannot be given.";
        }

        return victims.Count(id => state.People[id].Rank >= Rank.Acolyte) < next.Acolytes ? $"The dark demands {next.Price}." : null;
    }

    /// <inheritdoc />
    public bool Offer(IReadOnlyList<int> victims)
    {
        if (Refusal(victims) is not null)
        {
            return false;
        }

        GameState state = session.State;
        CultState cult = state.Cult;
        DarkDepth depth = Next!;
        foreach (Person person in victims.Select(id => state.People[id]))
        {
            person.Gone = true;
            person.IsFollower = false;
            person.Rank = Rank.Follower;
            person.Mission = 0;
            person.Path.Clear();
            person.At = -1;
            person.Goal = -1;
            journal.Write($"{person.Name} is given to the dark.", Tone.Omen);
        }

        foreach (Person person in state.Followers)
        {
            person.Loyalty = Math.Max(0, person.Loyalty - 4);
        }

        cult.DarkLevel = depth.Level;
        cult.PowerReady[offeringKey] = state.Minutes + 2880;
        cult.Essence += 25 * depth.Level;
        bool covered = state.Followers.Any(person => person.Role == Role.Officer);
        cult.Heat = Math.Min(100, cult.Heat + (victims.Count * (covered ? 4 : 8) * state.Wariness.Notice));
        Dress();
        journal.Write($"{depth.Name}: {depth.Boon}", Tone.Omen);
        signals.Show(EffectKind.Summon, state.Prophet.Position);
        signals.Play(Cue.Spell);
        return true;
    }

    /// <inheritdoc />
    public int Places(Rank rank)
    {
        int depth = session.State.Cult.DarkLevel;
        return rank switch
        {
            Rank.Acolyte => depth >= 2 ? depth + 1 : 0,
            Rank.HighPriest => Math.Max(0, depth - 2),
            _ => int.MaxValue,
        };
    }

    /// <inheritdoc />
    public (int Money, int Essence) Cost(Rank rank)
        => rank == Rank.HighPriest ? (600, 40) : (200, 15);

    /// <inheritdoc />
    public string? PromoteRefusal(Person person)
    {
        GameState state = session.State;
        if (!person.IsFollower || person.Rank == Rank.HighPriest)
        {
            return "They can rise no higher.";
        }

        Rank rank = person.Rank + 1;
        if (Places(rank) == 0)
        {
            return $"The dark is not deep enough (depth {(rank == Rank.Acolyte ? 2 : 3)}).";
        }

        if (state.Followers.Count(other => other.Rank == rank) >= Places(rank))
        {
            return $"No more places ({Places(rank)}).";
        }

        if (person.Loyalty < 50)
        {
            return "They are not loyal enough (50).";
        }

        (int money, int essence) = Cost(rank);
        return state.Cult.Money < money || state.Cult.Essence < essence ? $"Needs {money.Dollars} and {essence} essence." : null;
    }

    /// <inheritdoc />
    public bool Promote(Person person)
    {
        if (PromoteRefusal(person) is not null)
        {
            return false;
        }

        Rank rank = person.Rank + 1;
        (int money, int essence) = Cost(rank);
        session.State.Cult.Money -= money;
        session.State.Cult.Essence -= essence;
        person.Rank = rank;
        person.Loyalty = 100;
        if (rank > person.Rewarded)
        {
            person.Skills = [.. person.Skills.Select(skill => skill + 2)];
            person.Rewarded = rank;
        }

        journal.Write($"{person.Name} is raised to {(rank == Rank.Acolyte ? "Acolyte" : "High Priest")}.", Tone.Omen, person.Id);
        signals.Show(person, Bubble.Eye);
        signals.Play(Cue.Join);
        return true;
    }

    /// <inheritdoc />
    public void Dress()
    {
        CultState cult = session.State.Cult;
        Person prophet = session.State.Prophet;
        // The prophet dresses the part as they climb.
        prophet.Look = session.State.Identity.Look(cult);
        // Only what is newly earned is added, so what they have learned by doing is kept.
        int renown = (cult.ReputationLevel / 4) - cult.GrownRenown;
        int depth = cult.DarkLevel - cult.GrownDepth;
        prophet.Skills = [prophet.Skills[0] + renown + depth, prophet.Skills[1] + renown + depth, prophet.Skills[2] + renown + depth, prophet.Skills[3] + (depth * 2)];
        cult.GrownRenown += renown;
        cult.GrownDepth += depth;
    }
}
