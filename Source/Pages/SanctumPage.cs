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
    public string Signature()
        => $"{session.State.Cult.SanctumLevel}|{session.State.Cult.ReputationLevel}|{headquarters.ExpandRefusal()}|{string.Join(',', sanctums.Upgrades.Select(upgrade => headquarters.FitRefusal(upgrade.Upgrade) ?? "ok"))}|{daily.Forecast()}|{flock.Count}|{flock.Capacity}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        CultState cult = session.State.Cult;
        SanctumLevel level = sanctums.Get(cult.SanctumLevel);
        into.Heading(level.Name);
        into.Text($"Room for {flock.Capacity} {(flock.Capacity == 1 ? "follower" : "followers")}.", "Faint");
        into.Action("Find it", attention.WatchHome);

        if (cult.SanctumLevel < sanctums.Levels.Count - 1)
        {
            SanctumLevel next = sanctums.Get(cult.SanctumLevel + 1);
            VBoxContainer card = into.Card();
            card.Heading($"Next: {next.Name}");
            string supplies = next.Supplies > 0 ? $" and {next.Supplies} supplies" : string.Empty;
            card.Text($"Room for {next.Capacity + flock.Capacity - level.Capacity}. {headquarters.Price(next.Money).Dollars}{supplies} to move in, then {next.Upkeep.Dollars} a day.", "Faint");
            string? refusal = headquarters.ExpandRefusal();
            card.Action("Move in", () => headquarters.Expand(), refusal);
            if (refusal is not null)
            {
                card.Text(refusal, "Faint");
            }
        }

        Books(into);

        List<UpgradeDefinition> rooms = [.. sanctums.Upgrades.Where(upgrade => upgrade.ReputationLevel <= cult.ReputationLevel)];
        if (rooms.Count > 0)
        {
            into.Heading("Rooms");
        }

        foreach (UpgradeDefinition upgrade in rooms)
        {
            VBoxContainer card = into.Card();
            HBoxContainer top = card.Row();
            top.Text(upgrade.Name);
            if (cult.Upgrades.Contains(upgrade.Upgrade))
            {
                top.Tag("Built", "Heading");
            }
            else
            {
                top.Action("Build", () => headquarters.Fit(upgrade.Upgrade), headquarters.FitRefusal(upgrade.Upgrade));
            }

            card.Text(upgrade.Effect, "Faint");
            if (!cult.Upgrades.Contains(upgrade.Upgrade))
            {
                card.Text($"{headquarters.Price(upgrade.Money).Dollars}, {upgrade.Supplies} supplies", "Faint");
            }
        }
    }

    private void Books(VBoxContainer into)
    {
        Accounts accounts = daily.Forecast();
        List<string> lines = [$"Tithes +{accounts.Tithes.Dollars}"];
        if (accounts.Protection > 0)
        {
            lines.Add($"Protection +{accounts.Protection.Dollars}");
        }

        if (accounts.Business > 0)
        {
            lines.Add($"Businesses +{accounts.Business.Dollars}");
        }

        lines.Add($"Rent and upkeep -{accounts.Upkeep.Dollars}");
        lines.Add($"In all {(accounts.Net < 0 ? "-" : "+")}{Math.Abs(accounts.Net).Dollars}");
        if (unlocks.Has(Feature.Supplies))
        {
            lines.Add($"Supplies eaten {accounts.SuppliesUsed}");
            if (accounts.SuppliesGained > 0)
            {
                lines.Add($"Supplies arriving {accounts.SuppliesGained}");
            }
        }

        if (accounts.PamphletsGained > 0)
        {
            lines.Add($"Pamphlets printed {accounts.PamphletsGained}");
        }

        if (accounts.EssenceGained > 0 && unlocks.Has(Feature.DarkArts))
        {
            lines.Add($"Essence gathering {accounts.EssenceGained}");
        }

        if (unlocks.Has(Feature.Heat))
        {
            lines.Add($"Police attention fades {accounts.Cooling:0}");
        }

        VBoxContainer books = into.Card();
        books.Heading("At midnight");
        books.Text(string.Join('\n', lines), "Faint");
    }
}
