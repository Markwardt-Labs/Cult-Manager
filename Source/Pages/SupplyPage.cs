namespace Markwardt.CultManager;

/// <summary>
/// The supply page: what the cult holds of each thing and what a day adds and takes.
/// </summary>
internal interface ISupplyPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SupplyPage(IGameSession session, ISupply supply, IDuties duties, IUnlocks unlocks) : ISupplyPage
{
    private readonly int named = 8;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Supply;

    /// <inheritdoc />
    public string Title => "Supply";

    /// <inheritdoc />
    public string About => "What a day brings and takes as things stand: duties at their set rates, around the clock, and what each midnight settles. Missions, spells and other one-off takings and costs are not counted.";

    /// <inheritdoc />
    public string Signature()
        => string.Join(
            '|',
            string.Join(';', Shown().Select(commodity => $"{commodity}{Stock(commodity)}")),
            string.Join(';', supply.Flows().Select(flow => $"{flow.Commodity}{flow.Source}{Amount(flow.Commodity, flow.Daily)}")),
            string.Join(';', Held()));

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        IReadOnlyList<Flow> flows = supply.Flows();
        foreach (Commodity commodity in Shown())
        {
            Account(into.Card(), commodity, [.. flows.Where(flow => flow.Commodity == commodity)]);
        }

        List<string> held = [.. Held()];
        if (held.Count > 0)
        {
            VBoxContainer card = into.Card();
            card.Section("Held up, so not counted");
            foreach (string line in held.Take(named))
            {
                card.Note(line, Palette.Gold);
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
        header.Line($"{Name(commodity)}: {Stock(commodity)}", "Section");
        if (flows.Count == 0)
        {
            header.Tag("no change", "Faint");
            return;
        }

        double net = flows.Sum(flow => flow.Daily);
        // Police attention is the one thing that is better falling.
        bool good = commodity == Commodity.Heat ? net <= 0 : net >= 0;
        header.Tag($"{Amount(commodity, net)} a day").AddThemeColorOverride("font_color", good ? Palette.Good : Palette.Bad);
        GridContainer lines = card.Grid(2);
        foreach (Flow flow in flows.OrderByDescending(flow => flow.Daily))
        {
            Label amount = lines.Tag(Amount(commodity, flow.Daily), "Faint");
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            amount.CustomMinimumSize = new Vector2(48, 0);
            lines.Line(flow.Source, "Faint");
        }

        if (commodity != Commodity.Heat && net < 0)
        {
            int days = (int)(Held(commodity) / -net);
            card.Note(days == 0 ? "Runs out within a day." : $"Runs out in about {days} {(days == 1 ? "day" : "days")}.", Palette.Bad);
        }

        if (commodity == Commodity.Pamphlets && duties.Working.Any(person => person.Doing == DutyKind.Print))
        {
            card.Note("Printing stops once there are sixty.");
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

    private IEnumerable<string> Held()
        => session.State.People
            .Where(person => person.Doing is not null)
            .Select(person => duties.Waiting(person) is string reason ? $"{(person.IsProphet ? "You" : person.Name)}: {duties.Words(person)}. {reason}" : null)
            .OfType<string>();

    private int Held(Commodity commodity)
        => commodity switch
        {
            Commodity.Money => session.State.Cult.Money,
            Commodity.Supplies => session.State.Cult.Supplies,
            Commodity.Pamphlets => session.State.Cult.Pamphlets,
            Commodity.Essence => session.State.Cult.Essence,
            _ => (int)session.State.Cult.Heat,
        };

    private string Stock(Commodity commodity)
        => commodity == Commodity.Money ? Held(commodity).Dollars : $"{Held(commodity)}";

    private string Name(Commodity commodity)
        => commodity switch
        {
            Commodity.Heat => "Police attention",
            Commodity.Essence => "Dark essence",
            _ => $"{commodity}",
        };

    private string Amount(Commodity commodity, double amount)
    {
        string sign = amount < 0 ? "-" : "+";
        string size = Math.Abs(amount).ToString(commodity == Commodity.Money ? "0" : "0.#", CultureInfo.InvariantCulture);
        return commodity == Commodity.Money ? $"{sign}${size}" : $"{sign}{size}";
    }
}
