namespace Markwardt.CultManager;

/// <summary>
/// The cult's routine accounts: income and upkeep at midnight, and propaganda by the hour.
/// </summary>
internal interface IDailyRound
{
    /// <summary>
    /// Works out what the next midnight will bring.
    /// </summary>
    /// <returns>The accounts.</returns>
    Accounts Forecast();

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
internal sealed class DailyRound(IGameSession session, ISanctumCatalog sanctums, IFlock flock, IJournal journal) : IDailyRound
{
    private readonly int campaignCost = 80;

    /// <inheritdoc />
    public Accounts Forecast()
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        List<Person> followers = [.. state.Followers];
        double cooling = 10 + (cult.Upgrades.Contains(Upgrade.Safehouse) ? 6 : 0) + (cult.Patron == Patron.ManyEyed ? 4 : 0)
            + (followers.Count(person => person.Role == Role.Officer) * 3) + (cult.ElectionWon ? 8 : 0) + (cult.Campaign == Campaign.Order ? 10 : 0);
        return new Accounts
        {
            Tithes = followers.Where(person => person.JailedUntil <= state.Minutes).Sum(person => person.Work >= 0 ? person.Wealth * 7 : 4),
            Protection = cult.Protected.Sum(id => session.Town.Sites[id].Type.Protection),
            Business = cult.Owned.Sum(id => session.Town.Sites[id].Type.Income),
            Upkeep = sanctums.Get(cult.SanctumLevel).Upkeep + (cult.Campaign == Campaign.None ? 0 : campaignCost),
            SuppliesUsed = followers.Count / 5,
            Cooling = cooling,
        };
    }

    /// <inheritdoc />
    public void Midnight()
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        Accounts accounts = Forecast();
        bool unpaid = cult.Money + accounts.Net < 0;
        cult.Money = Math.Max(0, cult.Money + accounts.Net);
        if (unpaid)
        {
            cult.Campaign = Campaign.None;
            journal.Write("The bills could not be paid.", Tone.Bad);
        }

        if (cult.Upgrades.Contains(Upgrade.PrintingPress))
        {
            cult.Pamphlets += 20;
        }

        if (cult.Upgrades.Contains(Upgrade.Pantry))
        {
            cult.Supplies += 4;
        }

        if (cult.Upgrades.Contains(Upgrade.RitualChamber))
        {
            cult.Essence += 5;
        }

        bool hungry = cult.Supplies < accounts.SuppliesUsed;
        cult.Supplies = Math.Max(0, cult.Supplies - accounts.SuppliesUsed);
        cult.Heat = Math.Max(0, cult.Heat - accounts.Cooling);
        journal.Write($"The day's takings: ${accounts.Net}.", accounts.Net >= 0 ? Tone.Plain : Tone.Bad);

        double devotion = (hungry || unpaid ? -10 : 3) + (cult.Heat > 70 ? -4 : 0) + (cult.Upgrades.Contains(Upgrade.Dormitory) ? 1 : 0) + (cult.Patron == Patron.DrownedMother ? 2 : 0);
        if (hungry)
        {
            journal.Write("There is not enough to feed the faithful.", Tone.Bad);
        }

        foreach (Person person in state.Followers.ToList())
        {
            person.Loyalty = Math.Clamp(person.Loyalty + devotion, 0, 100);
            if (person.Loyalty < 15)
            {
                flock.Lose(person, $"{person.Name} has lost faith and left.");
            }
        }

        // Without reminding, the unconvinced drift back to their own lives.
        foreach (Person person in state.People.Where(person => !person.IsFollower && !person.IsProphet))
        {
            person.Conviction = Math.Max(0, person.Conviction - 1);
        }
    }

    /// <inheritdoc />
    public void Hour()
    {
        CultState cult = session.State.Cult;
        if (cult.Campaign == Campaign.None && cult.Billboards.Count == 0)
        {
            return;
        }

        double air = cult.Campaign switch
        {
            Campaign.Hope => 8,
            Campaign.Fear or Campaign.Order => 4.5,
            _ => 0,
        };
        air *= cult.Voices >= 2 ? 1.4 : 1;
        air *= cult.Upgrades.Contains(Upgrade.BroadcastBooth) ? 1.33 : 1;
        double daily = air + (cult.Billboards.Count * 0.8);
        foreach (Person person in session.State.People.Where(person => !person.IsFollower && !person.IsProphet))
        {
            flock.Sway(person, daily / 24);
        }
    }
}
