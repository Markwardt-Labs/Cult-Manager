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
        room.Line($"Room for {flock.Capacity} {(flock.Capacity == 1 ? "follower" : "followers")}", "Value");
        room.Small("Find it", attention.WatchHome);

        if (cult.SanctumLevel < sanctums.Levels.Count - 1)
        {
            SanctumLevel next = sanctums.Get(cult.SanctumLevel + 1);
            VBoxContainer card = into.Card();
            HBoxContainer top = card.Row();
            top.Line($"Next: {next.Name}", "Section");
            string? refusal = headquarters.ExpandRefusal();
            top.Small("Move in", () => headquarters.Expand(), refusal);
            string supplies = next.Supplies > 0 ? $" and {next.Supplies}{Icon.Supplies.Glyph}" : string.Empty;
            card.Note($"Room for {next.Capacity + flock.Capacity - level.Capacity}; {headquarters.Price(next.Funds).AsFunds}{supplies} to move in, {next.Upkeep.AsFunds} a day");
        }

        Books(into);

        List<UpgradeDefinition> rooms = [.. sanctums.Upgrades.Where(upgrade => upgrade.ReputationLevel <= cult.ReputationLevel).OrderBy(upgrade => upgrade.ReputationLevel).ThenBy(upgrade => upgrade.Funds)];
        if (rooms.Count > 0)
        {
            into.Section("Rooms");
        }

        foreach (UpgradeDefinition upgrade in rooms)
        {
            VBoxContainer card = into.Card();
            HBoxContainer top = card.Row(6);
            top.Line(upgrade.Name).Explain(upgrade.Effect);
            if (cult.Upgrades.Contains(upgrade.Upgrade))
            {
                top.Tag("Built", "Section");
            }
            else
            {
                top.Tag($"{headquarters.Price(upgrade.Funds).AsFunds}  {upgrade.Supplies}{Icon.Supplies.Glyph}", "Faint");
                top.Small("Build", () => headquarters.Fit(upgrade.Upgrade), headquarters.FitRefusal(upgrade.Upgrade), upgrade.Effect);
            }
        }

        if (sanctums.Upgrades.Where(upgrade => upgrade.ReputationLevel > cult.ReputationLevel).OrderBy(upgrade => upgrade.ReputationLevel).ThenBy(upgrade => upgrade.Funds).FirstOrDefault() is UpgradeDefinition coming)
        {
            into.Note($"Next room: {coming.Name}, level {coming.ReputationLevel}").Explain(coming.Effect);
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
            Entry(lines, "Protection", $"+{accounts.Protection.AsFunds}");
        }

        if (accounts.Business > 0)
        {
            Entry(lines, "Businesses", $"+{accounts.Business.AsFunds}");
        }

        Entry(lines, "Rent and upkeep", $"-{accounts.Upkeep.AsFunds}", tooltip: session.State.Cult.Campaign == Campaign.None && !session.State.Cult.CampaignOwed ? string.Empty : $"Includes {daily.CampaignCost.AsFunds} of airtime.");
        Entry(lines, "In all", $"{(accounts.Net < 0 ? "-" : "+")}{Math.Abs(accounts.Net).AsFunds}", accounts.Net < 0 ? Palette.Bad : Palette.Good);
        if (unlocks.Has(Feature.Supplies))
        {
            Entry(lines, "Eaten", $"{accounts.SuppliesUsed}{Icon.Supplies.Glyph}");
            if (accounts.SuppliesGained > 0)
            {
                Entry(lines, "Arriving", $"{accounts.SuppliesGained}{Icon.Supplies.Glyph}");
            }
        }

        if (accounts.PamphletsGained > 0)
        {
            Entry(lines, "Printed", $"{accounts.PamphletsGained}{Icon.Pamphlets.Glyph}");
        }

        if (accounts.EssenceGained > 0 && unlocks.Has(Feature.DarkArts))
        {
            Entry(lines, "Gathering", $"{accounts.EssenceGained}{Icon.Essence.Glyph}");
        }

        if (unlocks.Has(Feature.Heat))
        {
            Entry(lines, "Fading", $"{accounts.Cooling:0}{Icon.Heat.Glyph}");
        }
    }

    private void Entry(GridContainer into, string what, string amount, Color? color = null, string tooltip = "")
    {
        into.Line(what, "Faint");
        Label figure = into.Tag(amount, "Value");
        figure.HorizontalAlignment = HorizontalAlignment.Right;
        if (tooltip.Length > 0)
        {
            figure.Explain(tooltip);
        }

        if (color is Color tint)
        {
            figure.AddThemeColorOverride("font_color", tint);
        }
    }
}
