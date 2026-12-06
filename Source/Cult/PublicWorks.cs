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
internal sealed class PublicWorks(IGameSession session, IUnlocks unlocks, INewsFeed news, ISignals signals, IReputation reputation) : IPublicWorks
{
    /// <inheritdoc />
    public IReadOnlyList<PublicWorkDefinition> All { get; } =
    [
        new() { Kind = PublicWork.SoupKitchen, Name = "Open a soup kitchen", Brings = $"The faithful eat there and use none of your {Icon.Supplies.Glyph}.", Funds = 400000, Supplies = 20 },
        new() { Kind = PublicWork.ClinicWing, Name = "Build a clinic wing", Brings = "Your hurt are back on their feet in half the time.", Funds = 600000 },
        new() { Kind = PublicWork.PensionFund, Name = "Fund police pensions", Brings = $"{Icon.Heat.Glyph} cools 6 more a day.", Funds = 800000 },
        new() { Kind = PublicWork.Playground, Name = "Build a playground", Brings = "Swings and a slide in the park: the town warms to you a little every day.", Funds = 500000, Supplies = 10 },
        new() { Kind = PublicWork.ReadingRoom, Name = "Open a reading room", Brings = "Newspapers and a card catalog: investigations go a sixth faster.", Funds = 700000 },
        new() { Kind = PublicWork.CommunityGarden, Name = "Plant a community garden", Brings = $"Raised beds behind the church: 5{Icon.Supplies.Glyph} a day.", Funds = 450000 },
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
            : cult.LastWorkDay == session.State.Evening ? "The town needs till tomorrow to take in the last one."
            : cult.Funds < definition.Funds ? $"You need {definition.Funds.AsFunds}."
            : cult.Supplies < definition.Supplies ? $"You need {definition.Supplies}{Icon.Supplies.Glyph}."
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
        state.Cult.Funds -= definition.Funds;
        state.Cult.Supplies -= definition.Supplies;
        state.Cult.Works.Add(work);
        state.Cult.LastWorkDay = state.Evening;
        foreach (WorkPlot plot in session.Town.Works.Where(plot => plot.Work == work))
        {
            session.Town.Wall(plot.Region);
        }

        reputation.Earn(Deed.GoodWorks, state.Prophet);
        foreach (Person person in state.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone))
        {
            person.Opinion = Math.Min(100, person.Opinion + Goodwill);
        }

        news.Post($"{definition.Name}: done. {definition.Brings}", Tone.Good, site: session.Town.First(definition.At).Id);
        signals.Play(Cue.Success);
        return true;
    }
}
