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
    /// Gets how many followers there are.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// Tells whether somebody can be sent on a mission now.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>Whether they are the prophet or a follower, and idle, free and fit.</returns>
    bool Free(Person person);

    /// <summary>
    /// Moves somebody toward belief, and takes them in if they are convinced.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="amount">The strength of the argument, before their own openness.</param>
    void Sway(Person person, double amount);

    /// <summary>
    /// Takes a follower out of the cult.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="reason">What the journal says.</param>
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
internal sealed class Flock(IGameSession session, ISanctumCatalog sanctums, IJournal journal, ISignals signals) : IFlock
{
    private readonly double conviction = 75;
    private readonly int mastery = 8;
    private int fullNoticeDay;

    /// <inheritdoc />
    public int Capacity => sanctums.Get(session.State.Cult.SanctumLevel).Capacity + (session.State.Cult.Upgrades.Contains(Upgrade.Dormitory) ? 8 : 0);

    /// <inheritdoc />
    public int Count => session.State.Followers.Count();

    /// <inheritdoc />
    public bool Free(Person person)
        => (person.IsFollower || person.IsProphet) && person.Mission == 0 && person.JailedUntil <= session.State.Minutes && person.HurtUntil <= session.State.Minutes;

    /// <inheritdoc />
    public void Sway(Person person, double amount)
    {
        if (person.IsFollower || person.IsProphet || amount <= 0)
        {
            return;
        }

        person.Conviction = Math.Min(conviction, person.Conviction + (amount * person.Susceptibility));
        if (person.Conviction < conviction)
        {
            return;
        }

        if (Count < Capacity)
        {
            Take(person);
            return;
        }

        person.Conviction = conviction - 1;
        if (fullNoticeDay != session.State.Day)
        {
            fullNoticeDay = session.State.Day;
            journal.Write($"{person.Name} would join, but your sanctum is full.", Tone.Bad);
        }
    }

    /// <inheritdoc />
    public void Lose(Person person, string reason)
    {
        person.IsFollower = false;
        person.Conviction = 30;
        if (person.Look is 19 or 20)
        {
            person.Look = 0;
        }

        journal.Write(reason, Tone.Bad);
    }

    /// <inheritdoc />
    public void Jail(Person person, double days)
    {
        person.JailedUntil = session.State.Minutes + (days * 1440);
        journal.Write($"{person.Name} has been arrested.", Tone.Bad);
    }

    /// <inheritdoc />
    public void Hurt(Person person, double hours)
    {
        person.HurtUntil = session.State.Minutes + (hours * 60);
        person.Goal = -1;
    }

    /// <inheritdoc />
    public void Train(Person person, Skill skill)
    {
        person.Experience++;
        int every = session.State.Cult.Upgrades.Contains(Upgrade.TrainingYard) ? 2 : 3;
        if (person.Experience % every == 0 && person.Skills[(int)skill] < mastery)
        {
            person.Skills[(int)skill]++;
            journal.Write($"{person.Name} grows in {skill.ToString().ToLowerInvariant()}.", Tone.Good);
        }
    }

    private void Take(Person person)
    {
        person.IsFollower = true;
        person.Conviction = 100;
        person.Loyalty = session.State.Cult.Patron == Patron.DrownedMother ? 75 : 60;
        journal.Write($"{person.Name}, {person.Role.ToString().ToLowerInvariant()}, has joined the faithful.", Tone.Good);
        signals.Show(person, Bubble.Heart);
        signals.Play(Cue.Join);
    }
}
