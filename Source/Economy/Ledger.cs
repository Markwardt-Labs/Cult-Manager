namespace Markwardt.CultManager;

/// <summary>
/// Spells out where the cult's money, supplies and police attention are heading.
/// </summary>
internal interface ILedger
{
    /// <summary>
    /// Gets what the next midnight will do to the money.
    /// </summary>
    string Money { get; }

    /// <summary>
    /// Gets how long the supplies will last.
    /// </summary>
    string Supplies { get; }

    /// <summary>
    /// Gets how police attention fades and what it brings.
    /// </summary>
    string Heat { get; }
}

/// <inheritdoc />
internal sealed class Ledger(IGameSession session, IDailyRound daily, IUnlocks unlocks) : ILedger
{
    /// <inheritdoc />
    public string Money
    {
        get
        {
            // The nightly accounts are not spoken of until the journal has been.
            if (!unlocks.Has(Feature.Journal))
            {
                return "Money";
            }

            Accounts accounts = daily.Forecast();
            List<string> lines = ["Money", "At midnight:", $"Tithes  +${accounts.Tithes}"];
            if (accounts.Protection > 0)
            {
                lines.Add($"Protection  +${accounts.Protection}");
            }

            if (accounts.Business > 0)
            {
                lines.Add($"Businesses  +${accounts.Business}");
            }

            if (accounts.Upkeep > 0)
            {
                lines.Add($"Rent and upkeep  -${accounts.Upkeep}");
            }

            lines.Add($"In all  {(accounts.Net < 0 ? "-" : "+")}${Math.Abs(accounts.Net)}");
            if (session.State.Cult.Money + accounts.Net < 0)
            {
                lines.Add("The bills cannot be met: loyalty will suffer.");
            }

            return string.Join('\n', lines);
        }
    }

    /// <inheritdoc />
    public string Supplies
    {
        get
        {
            Accounts accounts = daily.Forecast();
            int stock = session.State.Cult.Supplies;
            List<string> lines = ["Supplies", accounts.SuppliesUsed == 0 ? "Too few followers to need feeding." : $"The faithful eat {accounts.SuppliesUsed} a night."];
            if (accounts.SuppliesGained > 0)
            {
                lines.Add($"{accounts.SuppliesGained} arrive each night.");
            }

            int shortfall = accounts.SuppliesUsed - accounts.SuppliesGained;
            if (shortfall > 0)
            {
                // What arrives overnight is on the table before anybody eats.
                int nights = stock / shortfall;
                lines.Add(nights == 0 ? "Not enough for tonight." : $"Enough for {nights} {(nights == 1 ? "night" : "nights")}.");
            }

            return string.Join('\n', lines);
        }
    }

    /// <inheritdoc />
    public string Heat
        => string.Join('\n', "Police attention", $"Fades by {daily.Forecast().Cooling:0} each night.", "At 50, detectives may arrest a follower overnight.", "At 75, they raid your home at 9 in the evening.");
}
