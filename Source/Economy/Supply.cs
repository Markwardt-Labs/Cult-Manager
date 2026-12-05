namespace Markwardt.CultManager;

/// <summary>
/// Adds up everything that comes in and goes out day after day: the duties at their set rates and what each
/// midnight settles. One-off takings and costs, as of missions and spells, are not part of it.
/// </summary>
internal interface ISupply
{
    /// <summary>
    /// Gets what comes in and goes out in a day, as things stand.
    /// </summary>
    /// <returns>The flows that are not nothing.</returns>
    IReadOnlyList<Flow> Flows();
}

/// <inheritdoc />
internal sealed class Supply(IGameSession session, IDuties duties, IDutyRules rules, IDutyCatalog catalog, IDailyRound daily) : ISupply
{
    private readonly int hours = 24;

    /// <inheritdoc />
    public IReadOnlyList<Flow> Flows()
        => [.. Duties().Concat(Nights()).Where(flow => Math.Abs(flow.Daily) >= 0.05)];

    // Those at the same thing are told of together.
    private IEnumerable<Flow> Duties()
        => duties.Working
            .SelectMany(Round)
            .GroupBy(part => (part.Commodity, part.Name, Gain: part.Daily > 0))
            .Select(group =>
            {
                int count = group.Count();
                return new Flow
                {
                    Commodity = group.Key.Commodity,
                    Source = count > 1 ? $"{group.Key.Name} ({count})" : group.Key.Name,
                    Daily = group.Sum(part => part.Daily),
                };
            });

    // A day of one person's duty. Those at work on somebody bring nothing that can be stored.
    private IEnumerable<(Commodity Commodity, string Name, double Daily)> Round(Person person)
    {
        DutyKind kind = person.Doing!.Value;
        DutyDefinition duty = catalog.Get(kind);
        string name = kind == DutyKind.Befriend ? $"{catalog.Get(person.Approach).Name} for prospects" : duty.Name;
        if (!duty.ForPerson)
        {
            foreach ((Goods good, double amount) in rules.Yields(kind, person))
            {
                yield return (Of(good), name, amount * hours);
            }
        }

        foreach ((Goods good, double amount) in rules.Uses(kind, person.Approach))
        {
            yield return (Of(good), name, -amount * hours);
        }

        if (duty.Heat > 0)
        {
            yield return (Commodity.Heat, name, duty.Heat * session.State.Wariness.Notice * hours);
        }
    }

    private IEnumerable<Flow> Nights()
    {
        Accounts accounts = daily.Forecast();
        return
        [
            new() { Commodity = Commodity.Money, Source = "Tithes", Daily = accounts.Tithes },
            new() { Commodity = Commodity.Money, Source = "Protection", Daily = accounts.Protection },
            new() { Commodity = Commodity.Money, Source = "Businesses", Daily = accounts.Business },
            new() { Commodity = Commodity.Money, Source = "Rent and upkeep", Daily = -accounts.Upkeep },
            new() { Commodity = Commodity.Supplies, Source = "Nightly deliveries", Daily = accounts.SuppliesGained },
            new() { Commodity = Commodity.Supplies, Source = "Feeding the faithful", Daily = -accounts.SuppliesUsed },
            new() { Commodity = Commodity.Pamphlets, Source = "Printed overnight", Daily = accounts.PamphletsGained },
            new() { Commodity = Commodity.Essence, Source = "Gathers overnight", Daily = accounts.EssenceGained },
            new() { Commodity = Commodity.Heat, Source = "Fades overnight", Daily = -accounts.Cooling },
        ];
    }

    private Commodity Of(Goods good)
        => good switch
        {
            Goods.Money => Commodity.Money,
            Goods.Supplies => Commodity.Supplies,
            Goods.Pamphlets => Commodity.Pamphlets,
            _ => Commodity.Essence,
        };
}
