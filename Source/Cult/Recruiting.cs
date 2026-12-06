namespace Markwardt.CultManager;

/// <summary>
/// The road from stranger to follower: finding out about somebody, winning their trust, then the rites.
/// </summary>
internal interface IRecruiting
{
    /// <summary>
    /// Gets how much somebody must trust the prophet before they can be brainwashed, which is completely.
    /// </summary>
    int Trust { get; }

    /// <summary>
    /// Gets how much trust somebody not seen to loses each night, unless it is complete.
    /// </summary>
    int Cooling { get; }

    /// <summary>
    /// Gets how much brainwashing somebody not seen to loses each night.
    /// </summary>
    int Fading { get; }

    /// <summary>
    /// Gets the trust at which somebody shows that they have taken to the prophet.
    /// </summary>
    int Fondness { get; }

    /// <summary>
    /// Gets the trust small talk alone can reach.
    /// </summary>
    int SmallTalk { get; }

    /// <summary>
    /// Gets the trust that somebody reluctant can still be brought to.
    /// </summary>
    int Doubtful { get; }

    /// <summary>
    /// Tells why somebody will not yet take the prophet seriously.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The reason, or null if they will.</returns>
    string? Reluctance(Person person);

    /// <summary>
    /// Learns who somebody is and what they need, which only an investigation does.
    /// </summary>
    /// <param name="person">Who.</param>
    void Reveal(Person person);

    /// <summary>
    /// Builds the trust of somebody the cult has found out about; a stranger gives none.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="amount">The strength of the effort, before their nature and standing weigh in.</param>
    /// <param name="limit">The most trust this kind of effort can reach.</param>
    /// <returns>The trust gained.</returns>
    int Warm(Person person, double amount, double limit = 100);

    /// <summary>
    /// Puts somebody who trusts the cult completely through a rite; at 100 brainwashing they join.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="amount">The strength of the rite.</param>
    /// <returns>The hold gained.</returns>
    int Wash(Person person, double amount);

    /// <summary>
    /// Lets a day's neglect cool everybody who has not joined, short of those who already trust completely.
    /// </summary>
    void Fade();
}

/// <inheritdoc />
internal sealed class Recruiting(IGameSession session, IReputationCatalog levels, IFlock flock, INewsFeed news) : IRecruiting
{
    private readonly double[] resistance = [1, 1.3, 1.6, 2, 2.6];

    /// <inheritdoc />
    public int Trust { get; } = 100;

    /// <inheritdoc />
    public int Cooling { get; } = 3;

    /// <inheritdoc />
    public int Fading { get; } = 2;

    /// <inheritdoc />
    public int Fondness { get; } = 70;

    /// <inheritdoc />
    public int Doubtful { get; } = 30;

    /// <inheritdoc />
    public int SmallTalk { get; } = 45;

    /// <inheritdoc />
    public string? Reluctance(Person person)
    {
        ReputationStep needed = levels.Hearing(person.Tier);
        return session.State.Cult.ReputationLevel >= needed.Level ? null : $"Will not listen before reputation level {needed.Level}.";
    }

    /// <inheritdoc />
    public void Reveal(Person person)
        => person.Known = true;

    /// <inheritdoc />
    public int Warm(Person person, double amount, double limit = 100)
    {
        if (!person.Known || person.IsFollower || person.IsProphet || person.Gone || amount <= 0)
        {
            return 0;
        }

        CultState cult = session.State.Cult;
        double bonus = (cult.DarkLevel >= 2 ? 1.5 : 1) * (Controls(SiteKind.Nightclub) ? 1.15 : 1) * (cult.Patron == Patron.DrownedMother ? 1.1 : 1);
        double gain = amount * Openness(person) / resistance[person.Tier] * bonus * session.State.Wariness.Trusting;
        double ceiling = Math.Min(limit, Reluctance(person) is null ? 100 : Doubtful);
        double before = person.Confidence;
        // A weak effort never undoes what a stronger one built.
        person.Confidence = Math.Max(before, Math.Min(ceiling, before + gain));
        return (int)Math.Round(person.Confidence - before);
    }

    /// <inheritdoc />
    public int Wash(Person person, double amount)
    {
        if (person.IsFollower || person.IsProphet || person.Gone || person.Confidence < Trust || Reluctance(person) is not null)
        {
            return 0;
        }

        CultState cult = session.State.Cult;
        double bonus = (cult.DarkLevel >= 3 ? 1.5 : 1) * (cult.Upgrades.Contains(Upgrade.RitualChamber) ? 1.25 : 1);
        double gain = amount * Openness(person) / Math.Sqrt(resistance[person.Tier]) * bonus * session.State.Wariness.Trusting;
        double before = person.Brainwash;
        person.Brainwash = Math.Min(100, before + gain);
        if (person.Brainwash >= 100)
        {
            if (flock.Count < flock.Capacity)
            {
                flock.Join(person);
            }
            else
            {
                person.Brainwash = 99;
                if (cult.FullNoticeDay != session.State.Day)
                {
                    cult.FullNoticeDay = session.State.Day;
                    news.Post($"{person.Name} would join, but you have no room. Find a bigger home, or cast somebody out.", Tone.Bad, person.Id);
                }
            }
        }

        return (int)Math.Round(person.Brainwash - before);
    }

    /// <inheritdoc />
    public void Fade()
    {
        // Nobody cools while somebody is at work on them, or on the way to what they were asked to.
        HashSet<int> tended = [.. session.State.Missions.SelectMany(mission => mission.Guests), .. session.State.People.Where(person => person.Subject >= 0).Select(person => person.Subject)];
        // Nor is the cult forgotten while it is still being put in front of everybody.
        CultState cult = session.State.Cult;
        bool reminded = cult.Billboards.Count > 0 || cult.Campaign != Campaign.None || Controls(SiteKind.Cinema);
        foreach (Person person in session.State.People.Where(person => !person.IsFollower && !person.IsProphet))
        {
            bool kept = tended.Contains(person.Id);
            // Complete trust holds, or whoever was not seen to that very night could not be brainwashed again.
            person.Confidence = Math.Max(0, person.Confidence - (kept || person.Confidence >= Trust ? 0 : Cooling));
            person.Brainwash = Math.Max(0, person.Brainwash - (kept ? 0 : Fading));
            person.Opinion = Math.Max(0, person.Opinion - (reminded ? 0 : 1));
        }
    }

    // Even the most closed mind can be worked on, slowly: the town's heads must be winnable in the end.
    private double Openness(Person person)
        => Math.Max(0.35, person.Susceptibility);

    private bool Controls(SiteKind kind)
        => session.State.Controlled.Any(site => session.Town.Sites[site].Kind == kind);
}
