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
            new() { Commodity = Commodity.Funds, Source = "Protection", Daily = accounts.Protection, Nightly = true },
            new() { Commodity = Commodity.Funds, Source = "Businesses", Daily = accounts.Business, Nightly = true },
            new() { Commodity = Commodity.Funds, Source = "Rent and upkeep", Daily = -accounts.Upkeep, Nightly = true },
            new() { Commodity = Commodity.Supplies, Source = "Nightly deliveries", Daily = accounts.SuppliesGained, Nightly = true },
            new() { Commodity = Commodity.Supplies, Source = "Feeding the faithful", Daily = -accounts.SuppliesUsed, Nightly = true },
            new() { Commodity = Commodity.Pamphlets, Source = "Printed overnight", Daily = accounts.PamphletsGained, Nightly = true },
            new() { Commodity = Commodity.Essence, Source = "Gathers overnight", Daily = accounts.EssenceGained, Nightly = true },
            new() { Commodity = Commodity.Heat, Source = "Fades overnight", Daily = -accounts.Cooling, Nightly = true },
        ];
    }

    private Commodity Of(Goods good)
        => good switch
        {
            Goods.Funds => Commodity.Funds,
            Goods.Supplies => Commodity.Supplies,
            Goods.Pamphlets => Commodity.Pamphlets,
            _ => Commodity.Essence,
        };
}
