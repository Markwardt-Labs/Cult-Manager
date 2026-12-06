namespace Markwardt.CultManager;

/// <summary>
/// The supply page: what the cult holds of each thing and what a day adds and takes.
/// </summary>
internal interface ISupplyPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SupplyPage(IGameSession session, ISupply supply, IDuties duties, IDutyRules rules, IUnlocks unlocks, IAttention attention) : ISupplyPage
{
    private readonly int named = 8;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Supply;

    /// <inheritdoc />
    public string Title => "Supply";

    /// <inheritdoc />
    public string About => $"What comes in and goes out as things stand: duties at their set rates while people are awake, and, after {Icon.Moon.Glyph}, what each midnight settles. Missions, spells and other one-off takings and costs are not counted.";

    /// <inheritdoc />
    public string Signature()
        => string.Join(
            '|',
            string.Join(';', Shown().Select(commodity => $"{commodity}{Stock(commodity)}")),
            string.Join(';', supply.Flows().Select(flow => $"{flow.Source}{Figure(flow).Text}")),
            string.Join(';', Held().Select(held => held.Words)));

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        IReadOnlyList<Flow> flows = supply.Flows();
        foreach (Commodity commodity in Shown())
        {
            Account(into.Card(), commodity, [.. flows.Where(flow => flow.Commodity == commodity)]);
        }

        List<(Person Person, string Words)> held = [.. Held()];
        if (held.Count > 0)
        {
            VBoxContainer card = into.Card();
            card.Section("Held up").Explain("Not counted above.");
            foreach ((Person person, string words) in held.Take(named))
            {
                Person stuck = person;
                card.Link(words, () =>
                {
                    attention.PickPerson(stuck.Id);
                    attention.Watch(stuck.Id);
                }, "Find them.").AddThemeColorOverride("font_color", Palette.Gold);
            }

            if (held.Count > named)
            {
                card.Note($"And {held.Count - named} more.");
            }
        }
    }

    private void Account(VBoxContainer card, Commodity commodity, IReadOnlyList<Flow> flows)
    {
        HBoxContainer header = card.Row(8);
        Label title = header.Line($"{commodity.Icon.Glyph} {Stock(commodity)}", "Section");
        title.Explain(commodity == Commodity.Pamphlets ? $"Pamphlets. Printing stops once there are {rules.PamphletLimit}." : $"{commodity.Icon.Named}.");
        if (flows.Count == 0)
        {
            header.Tag("no change", "Faint");
            return;
        }

        double net = flows.Sum(flow => flow.Daily);
        header.Flow().Rates(Sums(commodity, flows), figure => figure.Nightly ? "Settled at midnight, all together." : "All duties together.");
        GridContainer lines = card.Grid(2);
        foreach (Flow flow in flows.OrderBy(flow => flow.Nightly).ThenByDescending(flow => flow.Daily))
        {
            Label amount = lines.Tag(Figure(flow).Text, "Faint");
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            amount.CustomMinimumSize = new Vector2(48, 0);
            lines.Line(flow.Source, "Faint");
        }

        if (commodity != Commodity.Heat && net < 0)
        {
            int days = (int)(Held(commodity) / -net);
            card.Note(days == 0 ? "Runs out within a day." : $"Runs out in about {days} {(days == 1 ? "day" : "days")}.", Palette.Bad);
        }
    }

    // Only what the player has met.
    private IEnumerable<Commodity> Shown()
        => Enum.GetValues<Commodity>().Where(commodity => commodity switch
        {
            Commodity.Supplies => unlocks.Has(Feature.Supplies),
            Commodity.Pamphlets => unlocks.Has(Feature.Pamphlets),
            Commodity.Essence => unlocks.Has(Feature.DarkArts),
            Commodity.Heat => unlocks.Has(Feature.Heat),
            _ => true,
        });

    private IEnumerable<(Person Person, string Words)> Held()
        => session.State.People
            .Where(person => person.Doing is not null)
            .Select(person => duties.Waiting(person) is string reason ? (person, $"{(person.IsProphet ? "You" : person.Name)}: {duties.Words(person)}. {reason}") : default)
            .Where(held => held.person is not null)!;

    private int Held(Commodity commodity)
        => commodity switch
        {
            Commodity.Funds => session.State.Cult.Funds,
            Commodity.Supplies => session.State.Cult.Supplies,
            Commodity.Pamphlets => session.State.Cult.Pamphlets,
            Commodity.Essence => session.State.Cult.Essence,
            _ => (int)session.State.Cult.Heat,
        };

    private string Stock(Commodity commodity)
        => Held(commodity).Figure;

    // What the duties come to by the hour, then what midnight settles.
    private List<RateFigure> Sums(Commodity commodity, IReadOnlyList<Flow> flows)
        => [.. flows
            .GroupBy(flow => flow.Nightly)
            .OrderBy(group => group.Key)
            .Select(group => Figure(new() { Commodity = commodity, Source = string.Empty, Daily = group.Sum(flow => flow.Daily), Nightly = group.Key }))
            .Where(figure => Math.Abs(figure.Amount) >= 0.05)];

    private RateFigure Figure(Flow flow)
        => new() { Icon = flow.Commodity.Icon, Amount = flow.Nightly ? flow.Daily : flow.Daily * rules.Pace / 24, Nightly = flow.Nightly };
}
