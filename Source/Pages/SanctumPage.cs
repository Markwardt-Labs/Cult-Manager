namespace Markwardt.CultManager;

/// <summary>
/// The page of the cult's home and its accounts.
/// </summary>
internal interface ISanctumPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SanctumPage(IGameSession session, ISanctumCatalog sanctums, IHeadquarters headquarters, IDailyRound daily, IFlock flock, IUnlocks unlocks, IAttention attention) : ISanctumPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Sanctum;

    /// <inheritdoc />
    public string Title => sanctums.Get(session.State.Cult.SanctumLevel).Name;

    /// <inheritdoc />
    public string Signature()
        => $"{session.State.Cult.SanctumLevel}|{session.State.Cult.ReputationLevel}|{headquarters.ExpandRefusal()}|{string.Join(',', sanctums.Upgrades.Select(upgrade => headquarters.FitRefusal(upgrade.Upgrade) ?? "ok"))}|{daily.Forecast()}|{flock.Count}|{flock.Capacity}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        CultState cult = session.State.Cult;
        SanctumLevel level = sanctums.Get(cult.SanctumLevel);
        HBoxContainer room = into.Row();
        room.Line($"Room for {flock.Capacity} {(flock.Capacity == 1 ? "follower" : "followers")}.", "Value");
        room.Small("Find it", attention.WatchHome);

        if (cult.SanctumLevel < sanctums.Levels.Count - 1)
        {
            SanctumLevel next = sanctums.Get(cult.SanctumLevel + 1);
            VBoxContainer card = into.Card();
            HBoxContainer top = card.Row();
            top.Line($"Next: {next.Name}", "Section");
            string? refusal = headquarters.ExpandRefusal();
            top.Small("Move in", () => headquarters.Expand(), refusal);
            string supplies = next.Supplies > 0 ? $" and {next.Supplies} supplies" : string.Empty;
            card.Note($"Room for {next.Capacity + flock.Capacity - level.Capacity}. {headquarters.Price(next.Money).Dollars}{supplies} to move in, then {next.Upkeep.Dollars} a day.");
            if (refusal is not null)
            {
                card.Note(refusal, Palette.Bad);
            }
        }

        Books(into);

        List<UpgradeDefinition> rooms = [.. sanctums.Upgrades.Where(upgrade => upgrade.ReputationLevel <= cult.ReputationLevel)];
        if (rooms.Count > 0)
        {
            into.Section("Rooms");
        }

        foreach (UpgradeDefinition upgrade in rooms)
        {
            VBoxContainer card = into.Card();
            HBoxContainer top = card.Row(6);
            top.Line(upgrade.Name);
            if (cult.Upgrades.Contains(upgrade.Upgrade))
            {
                top.Tag("Built", "Section");
            }
            else
            {
                top.Tag($"{headquarters.Price(upgrade.Money).Dollars}, {upgrade.Supplies} supplies", "Faint");
                top.Small("Build", () => headquarters.Fit(upgrade.Upgrade), headquarters.FitRefusal(upgrade.Upgrade));
            }

            card.Note(upgrade.Effect);
        }
    }

    private void Books(VBoxContainer into)
    {
        Accounts accounts = daily.Forecast();
        VBoxContainer books = into.Card();
        books.Section("At midnight");
        GridContainer lines = books.Grid(2);
        if (accounts.Protection > 0)
        {
            Entry(lines, "Protection", $"+{accounts.Protection.Dollars}");
        }

        if (accounts.Business > 0)
        {
            Entry(lines, "Businesses", $"+{accounts.Business.Dollars}");
        }

        Entry(lines, "Rent and upkeep", $"-{accounts.Upkeep.Dollars}");
        Entry(lines, "In all", $"{(accounts.Net < 0 ? "-" : "+")}{Math.Abs(accounts.Net).Dollars}", accounts.Net < 0 ? Palette.Bad : Palette.Good);
        if (unlocks.Has(Feature.Supplies))
        {
            Entry(lines, "Supplies eaten", $"{accounts.SuppliesUsed}");
            if (accounts.SuppliesGained > 0)
            {
                Entry(lines, "Supplies arriving", $"{accounts.SuppliesGained}");
            }
        }

        if (accounts.PamphletsGained > 0)
        {
            Entry(lines, "Pamphlets printed", $"{accounts.PamphletsGained}");
        }

        if (accounts.EssenceGained > 0 && unlocks.Has(Feature.DarkArts))
        {
            Entry(lines, "Essence gathering", $"{accounts.EssenceGained}");
        }

        if (unlocks.Has(Feature.Heat))
        {
            Entry(lines, "Police attention fades", $"{accounts.Cooling:0}");
        }
    }

    private void Entry(GridContainer into, string what, string amount, Color? color = null)
    {
        into.Line(what, "Faint");
        Label figure = into.Tag(amount, "Value");
        figure.HorizontalAlignment = HorizontalAlignment.Right;
        if (color is Color tint)
        {
            figure.AddThemeColorOverride("font_color", tint);
        }
    }
}
