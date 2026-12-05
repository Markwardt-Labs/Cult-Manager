namespace Markwardt.CultManager;

/// <summary>
/// The good works: dear, paid for once, and each lasting.
/// </summary>
internal interface IPublicWorks
{
    /// <summary>
    /// Gets every good work there is.
    /// </summary>
    IReadOnlyList<PublicWorkDefinition> All { get; }

    /// <summary>
    /// Gets how much better each person outside the cult thinks of it for one more good work.
    /// </summary>
    int Goodwill { get; }

    /// <summary>
    /// Tells why a good work cannot be paid for now.
    /// </summary>
    /// <param name="work">The work.</param>
    /// <returns>The reason, or null.</returns>
    string? Refusal(PublicWork work);

    /// <summary>
    /// Pays for a good work.
    /// </summary>
    /// <param name="work">The work.</param>
    /// <returns>Whether it was done.</returns>
    bool Fund(PublicWork work);
}

/// <inheritdoc />
internal sealed class PublicWorks(IGameSession session, IUnlocks unlocks, IJournal journal, ISignals signals, IReputation reputation) : IPublicWorks
{
    /// <inheritdoc />
    public IReadOnlyList<PublicWorkDefinition> All { get; } =
    [
        new() { Kind = PublicWork.SoupKitchen, Name = "Open a soup kitchen", Brings = "The faithful eat there and use none of your supplies.", At = SiteKind.Park, Money = 4000, Supplies = 20 },
        new() { Kind = PublicWork.ClinicWing, Name = "Build a clinic wing", Brings = "Your hurt are back on their feet in half the time.", At = SiteKind.Clinic, Money = 6000 },
        new() { Kind = PublicWork.PensionFund, Name = "Fund police pensions", Brings = "Police attention cools 6 more a day.", At = SiteKind.PoliceStation, Money = 8000 },
    ];

    /// <inheritdoc />
    public int Goodwill { get; } = 5;

    /// <inheritdoc />
    public string? Refusal(PublicWork work)
    {
        CultState cult = session.State.Cult;
        PublicWorkDefinition definition = All.First(definition => definition.Kind == work);
        return !unlocks.Has(Feature.Support) ? "The town would not take it from you yet."
            : cult.Works.Contains(work) ? "That is done already."
            : cult.Money < definition.Money ? $"You need {definition.Money.Dollars}."
            : cult.Supplies < definition.Supplies ? $"You need {definition.Supplies} supplies."
            : null;
    }

    /// <inheritdoc />
    public bool Fund(PublicWork work)
    {
        if (Refusal(work) is not null)
        {
            return false;
        }

        GameState state = session.State;
        PublicWorkDefinition definition = All.First(definition => definition.Kind == work);
        state.Cult.Money -= definition.Money;
        state.Cult.Supplies -= definition.Supplies;
        state.Cult.Works.Add(work);
        reputation.Earn(Deed.GoodWorks, state.Prophet);
        foreach (Person person in state.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone))
        {
            person.Opinion = Math.Min(100, person.Opinion + Goodwill);
        }

        journal.Write($"{definition.Name}: done. {definition.Brings}", Tone.Good, site: session.Town.First(definition.At).Id);
        signals.Play(Cue.Success);
        return true;
    }
}
