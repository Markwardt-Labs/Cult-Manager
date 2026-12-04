namespace Markwardt.CultManager;

/// <summary>
/// The page of the headquarters and its accounts.
/// </summary>
internal interface ISanctumPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SanctumPage(IGameSession session, ISanctumCatalog sanctums, IHeadquarters headquarters, IDailyRound daily, IFlock flock, IAttention attention) : ISanctumPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Sanctum;

    /// <inheritdoc />
    public string Signature()
        => $"{session.State.Cult.SanctumLevel}|{headquarters.ExpandRefusal()}|{string.Join(',', sanctums.Upgrades.Select(upgrade => headquarters.FitRefusal(upgrade.Upgrade) ?? "ok"))}|{daily.Forecast()}|{flock.Count}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        CultState cult = session.State.Cult;
        SanctumLevel level = sanctums.Get(cult.SanctumLevel);
        into.Heading(level.Name);
        into.Text($"Holds {flock.Capacity} followers.", "Faint");
        into.Action("Find it", () => attention.Watch(session.Town.First(SiteKind.Headquarters).Center));

        if (cult.SanctumLevel < sanctums.Levels.Count)
        {
            SanctumLevel next = sanctums.Get(cult.SanctumLevel + 1);
            VBoxContainer card = into.Card();
            card.Heading($"Next: {next.Name}");
            card.Text($"Room for {next.Capacity}. ${next.Money} and {next.Supplies} supplies; ${next.Upkeep} a day.", "Faint");
            card.Action("Expand", () => headquarters.Expand(), headquarters.ExpandRefusal());
        }

        Accounts accounts = daily.Forecast();
        VBoxContainer books = into.Card();
        books.Heading("At midnight");
        books.Text($"Tithes +${accounts.Tithes}\nProtection +${accounts.Protection}\nBusinesses +${accounts.Business}\nUpkeep -${accounts.Upkeep}\nSupplies eaten {accounts.SuppliesUsed}\nHeat cools {accounts.Cooling:0}", "Faint");

        into.Heading("Rooms");
        foreach (UpgradeDefinition upgrade in sanctums.Upgrades.Where(upgrade => upgrade.Stage <= cult.Stage))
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
                card.Text($"${upgrade.Money}, {upgrade.Supplies} supplies", "Faint");
            }
        }
    }
}
