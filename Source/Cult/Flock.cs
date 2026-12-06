namespace Markwardt.CultManager;

/// <summary>
/// Who belongs to the cult, how people are drawn in and how they are lost.
/// </summary>
internal interface IFlock
{
    /// <summary>
    /// Gets how many followers the sanctum can hold.
    /// </summary>
    int Capacity { get; }

    /// <summary>
    /// Gets what can be done now to make room for more.
    /// </summary>
    string Remedy { get; }

    /// <summary>
    /// Gets how many followers there are.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// Gets the loyalty below which a follower is wavering.
    /// </summary>
    int Shaky { get; }

    /// <summary>
    /// Gets how many followers are wavering.
    /// </summary>
    int Wavering { get; }

    /// <summary>
    /// Gets the level past which a talent grows no further by use.
    /// </summary>
    int Mastery { get; }

    /// <summary>
    /// Tells whether somebody is able to act now.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>Whether they are the prophet or a follower, and idle, free, fit and not in a fight.</returns>
    bool Free(Person person);

    /// <summary>
    /// Takes somebody in as a follower.
    /// </summary>
    /// <param name="person">Who.</param>
    void Join(Person person);

    /// <summary>
    /// Takes a follower out of the cult.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="reason">The news of it.</param>
    void Lose(Person person, string reason);

    /// <summary>
    /// Locks somebody up.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="days">For how long.</param>
    void Jail(Person person, double days);

    /// <summary>
    /// Lays somebody up.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="hours">For how long.</param>
    void Hurt(Person person, double hours);

    /// <summary>
    /// Credits somebody with experience in a talent.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="skill">The talent used.</param>
    void Train(Person person, Skill skill);
}

/// <inheritdoc />
internal sealed class Flock(IGameSession session, ISanctumCatalog sanctums, INewsFeed news, ISignals signals, IReputation reputation) : IFlock
{
    private readonly int mastery = 8;

    /// <inheritdoc />
    public int Capacity => session.State.Locale == Locale.City
        ? session.State.Cult.Housing
        : sanctums.Get(session.State.Cult.SanctumLevel).Capacity
            + (session.State.Cult.Upgrades.Contains(Upgrade.Dormitory) ? 8 : 0)
            + (session.State.Controlled.Any(site => session.Town.Sites[site].Kind == SiteKind.Motel) ? 4 : 0);

    /// <inheritdoc />
    public string Remedy
    {
        get
        {
            CultState cult = session.State.Cult;
            bool further = cult.SanctumLevel + 1 < sanctums.Levels.Count;
            bool larger = further && sanctums.Get(cult.SanctumLevel + 1).ReputationLevel <= cult.ReputationLevel;
            UpgradeDefinition dormitory = sanctums.Upgrades.First(upgrade => upgrade.Upgrade == Upgrade.Dormitory);
            bool bunks = !cult.Upgrades.Contains(Upgrade.Dormitory) && cult.ReputationLevel >= dormitory.ReputationLevel && cult.SanctumLevel > 0;
            return (larger, bunks) switch
            {
                (true, true) => "Find a bigger home, fit a Dormitory, or cast somebody out.",
                (true, false) => "Find a bigger home, or cast somebody out.",
                (false, true) => "Fit a Dormitory, or cast somebody out.",
                _ => further ? "Cast somebody out, or wait until your reputation opens a bigger home." : "Cast somebody out to make room."
            };
        }
    }

    /// <inheritdoc />
    public int Count => session.State.Followers.Count();

    /// <inheritdoc />
    public int Shaky { get; } = 30;

    /// <inheritdoc />
    public int Wavering => session.State.Followers.Count(person => person.Loyalty < Shaky);

    /// <inheritdoc />
    public int Mastery => mastery;

    /// <inheritdoc />
    public bool Free(Person person)
        => (person.IsFollower || person.IsProphet) && !person.Gone && person.Mission == 0 && person.JailedUntil <= session.State.Minutes && person.HurtUntil <= session.State.Minutes
            && !session.State.Skirmishes.Any(skirmish => skirmish.Fighters.Any(fighter => fighter.Person == person.Id));

    /// <inheritdoc />
    public void Join(Person person)
    {
        if (person.IsFollower || person.IsProphet || person.Gone)
        {
            return;
        }

        person.IsFollower = true;
        person.Known = true;
        person.Confidence = 100;
        person.Brainwash = 100;
        person.Loyalty = session.State.Cult.Patron == Patron.DrownedMother ? 75 : 60;
        news.Post($"{person.Name}, {person.Title.ToLowerInvariant()}, has joined the faithful.", Tone.Good, person.Id);
        signals.Show(person, Bubble.Heart);
        signals.Float(person, "Joined!", Tone.Good);
        signals.Play(Cue.Join);
        session.State.Cult.Tally(Counter.Joined);
        reputation.Earn(Deed.Convert, person);
        if (person.Owns >= 0)
        {
            reputation.Earn(Deed.Takeover, person);
        }
    }

    /// <inheritdoc />
    public void Lose(Person person, string reason)
    {
        person.IsFollower = false;
        person.Confidence = 40;
        person.Brainwash = 0;
        person.Rewarded = (Rank)Math.Max((int)person.Rewarded, (int)person.Rank);
        person.Rank = Rank.Follower;
        person.Doing = null;
        person.Rounds = false;
        person.Subject = -1;
        person.Labor = new();
        if (person.Look is 19 or 20)
        {
            person.Look = person.Plain ?? 0;
        }

        news.Post(reason, Tone.Bad, person.Id);
        signals.Float(person, "Gone", Tone.Bad);
        signals.Show(person, Bubble.Anger);
        signals.Play(Cue.Failure);
        // A place is held only through whoever heads it, and would otherwise slip away unnoticed.
        if (person.Owns >= 0)
        {
            Site place = session.Town.Sites[person.Owns];
            news.Post($"{place.Name} is no longer yours.", Tone.Bad, site: place.Id);
        }

        session.State.Cult.Tally(Counter.Departed);
    }

    /// <inheritdoc />
    public void Jail(Person person, double days)
    {
        person.JailedUntil = session.State.Minutes + (days * 1440 * (session.State.Cult.Upgrades.Contains(Upgrade.Safehouse) && (person.IsFollower || person.IsProphet) ? 0.5 : 1));
        news.Post($"{person.Name} has been arrested.", Tone.Bad, person.Id);
        session.State.Cult.Tally(Counter.Arrests);
        signals.Float(person, "Arrested", Tone.Bad);
        signals.Play(Cue.Failure);
        signals.Alarm();
    }

    /// <inheritdoc />
    public void Hurt(Person person, double hours)
    {
        // The clinic's new wing looks after the cult's own first.
        bool own = person.IsFollower || person.IsProphet;
        double tended = own && session.State.Cult.Upgrades.Contains(Upgrade.Infirmary) ? 15 : own && session.State.Cult.Works.Contains(PublicWork.ClinicWing) ? 30 : 60;
        tended *= Holds(SiteKind.FireStation) ? 0.67 : 1;
        person.HurtUntil = session.State.Minutes + (hours * tended);
        person.Goal = -1;
    }

    /// <inheritdoc />
    public void Train(Person person, Skill skill)
    {
        int before = person.Experience;
        person.Experience += Holds(SiteKind.School) && before % 2 == 1 ? 2 : 1;
        int every = session.State.Cult.Upgrades.Contains(Upgrade.TrainingYard) ? 2 : 3;
        if (person.Experience / every > before / every && person.Skills[(int)skill] < mastery)
        {
            person.Skills[(int)skill]++;
            news.Post($"{person.Name} grows in {skill.ToString().ToLowerInvariant()}.", Tone.Good, person.Id);
            signals.Float(person, $"+1 {skill.ToString().ToLowerInvariant()}", Tone.Good);
        }
    }

    private bool Holds(SiteKind kind)
        => session.State.Controlled.Any(site => session.Town.Sites[site].Kind == kind);
}
