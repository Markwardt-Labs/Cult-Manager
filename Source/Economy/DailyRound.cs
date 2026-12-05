namespace Markwardt.CultManager;

/// <summary>
/// The cult's routine accounts: income and upkeep at midnight, and propaganda by the hour.
/// </summary>
internal interface IDailyRound
{
    /// <summary>
    /// Gets the loyalty below which a follower leaves at midnight.
    /// </summary>
    int Breaking { get; }

    /// <summary>
    /// Gets the rent and upkeep due at midnight, as in the forecast but without working the rest of it out.
    /// </summary>
    int Upkeep { get; }

    /// <summary>
    /// Works out what the next midnight will bring.
    /// </summary>
    /// <returns>The accounts.</returns>
    Accounts Forecast();

    /// <summary>
    /// Works out what the next midnight will do to loyalty, as things stand.
    /// </summary>
    /// <returns>The change and its causes.</returns>
    Mood Spirits();

    /// <summary>
    /// Settles the day at midnight.
    /// </summary>
    void Midnight();

    /// <summary>
    /// Lets the hour's propaganda work.
    /// </summary>
    void Hour();
}

/// <inheritdoc />
internal sealed class DailyRound(IGameSession session, ISanctumCatalog sanctums, IFlock flock, IJournal journal, IHoldings holdings, IRecruiting recruiting, IUnlocks unlocks, IDice dice, ISignals signals, IReputation reputation) : IDailyRound
{
    private readonly int campaignCost = 80;

    /// <inheritdoc />
    public int Breaking { get; } = 15;

    /// <inheritdoc />
    public int Upkeep => sanctums.Get(session.State.Cult.SanctumLevel).Upkeep + (session.State.Cult.Campaign == Campaign.None && !session.State.Cult.CampaignOwed ? 0 : campaignCost);

    /// <inheritdoc />
    public Accounts Forecast()
        // Whoever is let out before midnight pays that night.
        => Reckon((Math.Floor(session.State.Minutes / 1440) + 1) * 1440, 24 - (int)(session.State.Minutes % 1440 / 60));

    /// <inheritdoc />
    public Mood Spirits()
    {
        CultState cult = session.State.Cult;
        Accounts accounts = Forecast();
        return Spirits(cult.Supplies + accounts.SuppliesGained < accounts.SuppliesUsed, cult.Money + accounts.Net < 0, Math.Max(0, cult.Heat - accounts.Cooling));
    }

    /// <inheritdoc />
    public void Midnight()
    {
        Silence();
        GameState state = session.State;
        CultState cult = state.Cult;
        Accounts accounts = Reckon(state.Minutes, 0);
        bool aired = cult.CampaignOwed;
        cult.CampaignOwed = false;
        cult.CalmingHours = 0;
        bool unpaid = cult.Money + accounts.Net < 0;
        cult.Money = Math.Max(0, cult.Money + accounts.Net);
        if (unpaid)
        {
            cult.Campaign = Campaign.None;
            journal.Write("The bills could not be paid.", Tone.Bad);
            signals.Play(Cue.Failure);
            signals.Alarm();
        }
        else if (aired)
        {
            reputation.Earn(Deed.AirTime, state.Prophet);
        }

        cult.Pamphlets += accounts.PamphletsGained;
        cult.Supplies += accounts.SuppliesGained;
        cult.Essence += accounts.EssenceGained;

        bool hungry = cult.Supplies < accounts.SuppliesUsed;
        cult.Supplies = Math.Max(0, cult.Supplies - accounts.SuppliesUsed);
        cult.Heat = Math.Max(0, cult.Heat - accounts.Cooling);
        if (accounts.Net != 0)
        {
            journal.Write(accounts.Net > 0 ? $"The day's takings: {accounts.Net.Dollars}." : $"The day left the cult {(-accounts.Net).Dollars} poorer.", accounts.Net > 0 ? Tone.Plain : Tone.Bad);
        }

        double devotion = Spirits(hungry, unpaid, cult.Heat).Change;
        if (hungry)
        {
            journal.Write("There is not enough to feed the faithful.", Tone.Bad);
            signals.Play(Cue.Failure);
            signals.Alarm();
        }

        foreach (Person person in state.Followers.ToList())
        {
            person.Loyalty = Math.Clamp(person.Loyalty + devotion, 0, 100);
            if (person.Loyalty < Breaking)
            {
                flock.Lose(person, $"{person.Name} has lost faith and left.");
                signals.Play(Cue.Failure);
                signals.Alarm();
            }
        }

        recruiting.Fade();
        Gossip((holdings.Controls(SiteKind.Bar) ? 2 : 0) + (holdings.Controls(SiteKind.Library) ? 2 : 0) + (holdings.Controls(SiteKind.PostOffice) ? 3 : 0));
    }

    /// <inheritdoc />
    public void Hour()
    {
        Silence();
        GameState state = session.State;
        CultState cult = state.Cult;
        double slides = holdings.Controls(SiteKind.Cinema) ? 0.8 : 0;
        if (cult.Campaign == Campaign.None && cult.Billboards.Count == 0 && slides <= 0)
        {
            return;
        }

        cult.CampaignOwed |= cult.Campaign != Campaign.None;
        cult.CalmingHours += cult.Campaign == Campaign.Order ? 1 : 0;
        double air = cult.Campaign switch
        {
            Campaign.Hope => 8,
            Campaign.Fear or Campaign.Order => 4.5,
            _ => 0,
        };
        air *= state.Voices >= 2 ? 1.4 : 1;
        air *= cult.Upgrades.Contains(Upgrade.BroadcastBooth) ? 1.33 : 1;
        double daily = air + (cult.Billboards.Count * 0.8) + slides;
        foreach (Person person in state.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone))
        {
            person.Opinion = Math.Min(100, person.Opinion + (daily / 24 * Math.Max(0.35, person.Susceptibility)));
        }
    }

    // Calling for order calms the police for as much of the day as it airs, counting the hours still to come.
    private Accounts Reckon(double at, int toCome)
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        List<Person> followers = [.. state.Followers];
        double cooling = 10 + (cult.Upgrades.Contains(Upgrade.Safehouse) ? 6 : 0) + (cult.Patron == Patron.ManyEyed ? 4 : 0)
            + (followers.Count(person => person.Role == Role.Officer) * 3) + (holdings.Controls(SiteKind.PoliceStation) ? 8 : 0)
            + (holdings.Controls(SiteKind.Laundromat) ? 6 : 0) + (cult.ElectionWon ? 8 : 0) + (cult.Works.Contains(PublicWork.PensionFund) ? 6 : 0)
            + (10 * Math.Min(24, cult.CalmingHours + (cult.Campaign == Campaign.Order ? toCome : 0)) / 24.0);
        int tithes = followers.Where(person => person.JailedUntil <= at).Sum(person => person.Work >= 0 ? person.Wealth * 6 : 4);
        return new Accounts
        {
            Tithes = (int)(tithes * (holdings.Controls(SiteKind.Factory) ? 1.25 : 1)),
            // A business whose head has joined is owned outright, and pays nothing on top.
            Protection = cult.Protected.Except(state.Controlled).Sum(id => session.Town.Sites[id].Type.Protection),
            Business = state.Controlled.Sum(id => session.Town.Sites[id].Type.Income) + (holdings.Controls(SiteKind.Bank) ? Math.Min(500, cult.Money / 20) : 0),
            Upkeep = Upkeep,
            SuppliesUsed = unlocks.Has(Feature.Supplies) && !cult.Works.Contains(PublicWork.SoupKitchen) ? followers.Count / 5 : 0,
            Cooling = cooling,
            SuppliesGained = (cult.Upgrades.Contains(Upgrade.Pantry) ? 4 : 0) + (holdings.Controls(SiteKind.Supermarket) ? 6 : 0) + (holdings.Controls(SiteKind.Convenience) ? 3 : 0) + (holdings.Controls(SiteKind.BurgerBar) ? 4 : 0),
            PamphletsGained = (cult.Upgrades.Contains(Upgrade.PrintingPress) ? 20 : 0) + (holdings.Controls(SiteKind.PrintShop) ? 20 : 0),
            EssenceGained = (cult.Upgrades.Contains(Upgrade.RitualChamber) ? 5 : 0) + (cult.DarkLevel * 2) + (state.Followers.Count(person => person.Rank == Rank.HighPriest) * 4),
        };
    }

    private Mood Spirits(bool hungry, bool unpaid, double heat)
    {
        CultState cult = session.State.Cult;
        string want = hungry && unpaid ? "Hunger and unpaid bills" : hungry ? "Not enough to eat" : unpaid ? "Unpaid bills" : "Fed and housed";
        (string Cause, double Pull)[] causes =
        [
            (want, hungry || unpaid ? -10 : 3),
            ("Police attention", heat > 70 ? -4 : 0),
            ("The dormitory", cult.Upgrades.Contains(Upgrade.Dormitory) ? 1 : 0),
            ("The Drowned Mother", cult.Patron == Patron.DrownedMother ? 2 : 0),
            ("Acolytes among them", session.State.Followers.Count(person => person.Rank >= Rank.Acolyte) / 2),
        ];
        return new Mood { Causes = [.. causes.Where(cause => cause.Pull != 0)] };
    }

    // With neither the radio nor the paper left, there is nothing to pay for or to hear.
    private void Silence()
    {
        CultState cult = session.State.Cult;
        if (cult.Campaign != Campaign.None && session.State.Voices == 0)
        {
            cult.Campaign = Campaign.None;
            journal.Write("You have no voice left in town. The campaign falls silent.", Tone.Bad);
        }
    }

    private void Gossip(int count)
    {
        for (int i = 0; i < count; i++)
        {
            List<Person> strangers = [.. session.State.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone && !person.Known)];
            if (strangers.Count == 0)
            {
                return;
            }

            recruiting.Reveal(strangers[dice.Range(0, strangers.Count - 1)]);
        }
    }
}
