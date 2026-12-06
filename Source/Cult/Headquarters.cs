namespace Markwardt.CultManager;

/// <summary>
/// Building up the sanctum.
/// </summary>
internal interface IHeadquarters
{
    /// <summary>
    /// Raised when the sanctum grows.
    /// </summary>
    event Action? Rebuilt;

    /// <summary>
    /// Gets the place the cult calls home now.
    /// </summary>
    Site Base { get; }

    /// <summary>
    /// Names a place as the cult knows it.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <returns>Its name.</returns>
    string NameOf(Site site);

    /// <summary>
    /// Gets what something costs the cult, after any discount.
    /// </summary>
    /// <param name="funds">The list price.</param>
    /// <returns>The price.</returns>
    int Price(int funds);

    /// <summary>
    /// Tells why the sanctum cannot move up a level.
    /// </summary>
    /// <returns>The reason, or null if it can.</returns>
    string? ExpandRefusal();

    /// <summary>
    /// Moves up a level if it can.
    /// </summary>
    /// <returns>Whether it did.</returns>
    bool Expand();

    /// <summary>
    /// Tells why a room cannot be fitted.
    /// </summary>
    /// <param name="upgrade">The room.</param>
    /// <returns>The reason, or null if it can.</returns>
    string? FitRefusal(Upgrade upgrade);

    /// <summary>
    /// Fits a room if it can.
    /// </summary>
    /// <param name="upgrade">The room.</param>
    /// <returns>Whether it did.</returns>
    bool Fit(Upgrade upgrade);
}

/// <inheritdoc />
internal sealed class Headquarters(IGameSession session, ISanctumCatalog sanctums, ITownLife life, INewsFeed news, ISignals signals, IReputation reputation) : IHeadquarters
{
    /// <inheritdoc />
    public event Action? Rebuilt;

    /// <inheritdoc />
    public Site Base => session.Town.Base(session.State.Cult.SanctumLevel);

    /// <inheritdoc />
    public string NameOf(Site site)
        => site.Kind switch
        {
            SiteKind.Headquarters when session.State.Cult.SanctumLevel < 3 => "Vacant Lot",
            SiteKind.Headquarters => "Your Sanctum",
            _ => site.Name,
        };

    /// <inheritdoc />
    public int Price(int funds)
        => session.State.Controlled.Any(site => session.Town.Sites[site].Kind == SiteKind.Hardware) ? (int)(funds * 0.8) : funds;

    /// <inheritdoc />
    public string? ExpandRefusal()
    {
        CultState cult = session.State.Cult;
        if (session.State.Locale == Locale.City)
        {
            return "Your home is in Pine Valley.";
        }

        if (cult.SanctumLevel >= sanctums.Levels.Count - 1)
        {
            return "There is nowhere grander to go.";
        }

        SanctumLevel next = sanctums.Get(cult.SanctumLevel + 1);
        if (cult.ReputationLevel < next.ReputationLevel)
        {
            return $"Needs reputation level {next.ReputationLevel}.";
        }

        return Short(Price(next.Funds), next.Supplies);
    }

    /// <inheritdoc />
    public bool Expand()
    {
        if (ExpandRefusal() is not null)
        {
            return false;
        }

        CultState cult = session.State.Cult;
        SanctumLevel next = sanctums.Get(cult.SanctumLevel + 1);
        cult.Funds -= Price(next.Funds);
        cult.Supplies -= next.Supplies;
        cult.SanctumLevel = next.Level;
        Person prophet = session.State.Prophet;
        prophet.Home = Base.Id;
        // Held or laid up, they go nowhere; the sickbed moves with the home by itself.
        if (prophet.Mission == 0 && prophet.JailedUntil <= session.State.Minutes && prophet.HurtUntil <= session.State.Minutes)
        {
            life.Send(prophet, Base.Id, Activity.Waiting);
        }

        news.Post($"You move into {next.Phrase}.", Tone.Omen, site: Base.Id);
        reputation.Earn(Deed.MoveIn, session.State.Prophet);
        signals.Play(Cue.Stage);
        Rebuilt?.Invoke();
        return true;
    }

    /// <inheritdoc />
    public string? FitRefusal(Upgrade upgrade)
    {
        CultState cult = session.State.Cult;
        UpgradeDefinition definition = sanctums.Upgrades.First(candidate => candidate.Upgrade == upgrade);
        if (session.State.Locale == Locale.City)
        {
            return "Your home is in Pine Valley.";
        }

        if (cult.Upgrades.Contains(upgrade))
        {
            return "Already built.";
        }

        if (cult.ReputationLevel < definition.ReputationLevel)
        {
            return $"Needs reputation level {definition.ReputationLevel}.";
        }

        if (cult.SanctumLevel == 0)
        {
            return "Needs a roof of your own.";
        }

        return Short(Price(definition.Funds), definition.Supplies);
    }

    /// <inheritdoc />
    public bool Fit(Upgrade upgrade)
    {
        if (FitRefusal(upgrade) is not null)
        {
            return false;
        }

        UpgradeDefinition definition = sanctums.Upgrades.First(candidate => candidate.Upgrade == upgrade);
        session.State.Cult.Funds -= Price(definition.Funds);
        session.State.Cult.Supplies -= definition.Supplies;
        session.State.Cult.Upgrades.Add(upgrade);
        news.Post($"The {definition.Name} is ready.", Tone.Good, site: Base.Id);
        signals.Play(Cue.Coin);
        return true;
    }

    private string? Short(int funds, int supplies)
    {
        CultState cult = session.State.Cult;
        if (cult.Funds < funds)
        {
            // Both at once, or the second is only found out about once the first has been saved up.
            return cult.Supplies < supplies ? $"Needs {funds.AsFunds} and {supplies}{Icon.Supplies.Glyph}." : $"Needs {funds.AsFunds}.";
        }

        return cult.Supplies < supplies ? $"Needs {supplies}{Icon.Supplies.Glyph}." : null;
    }
}
