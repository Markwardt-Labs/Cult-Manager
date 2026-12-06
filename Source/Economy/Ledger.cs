namespace Markwardt.CultManager;

/// <summary>
/// Spells out where the cult's funds, supplies and police attention are heading.
/// </summary>
internal interface ILedger
{
    /// <summary>
    /// Gets what the next midnight will do to the funds.
    /// </summary>
    string Funds { get; }

    /// <summary>
    /// Gets how long the supplies will last.
    /// </summary>
    string Supplies { get; }

    /// <summary>
    /// Gets how police attention fades and what it brings.
    /// </summary>
    string Heat { get; }

    /// <summary>
    /// Gets what dark essence is for and where more comes from.
    /// </summary>
    string Essence { get; }

    /// <summary>
    /// Gets what the next midnight will do to loyalty, and who is closest to leaving.
    /// </summary>
    string Loyalty { get; }

    /// <summary>
    /// Gets what the cult has learned that raises loyalty.
    /// </summary>
    string Mending { get; }
}

/// <inheritdoc />
internal sealed class Ledger(IGameSession session, IDailyRound daily, IUnlocks unlocks, IFlock flock, IPoliceWork police) : ILedger
{
    /// <inheritdoc />
    public string Funds
    {
        get
        {
            // The nightly accounts are not spoken of until they have been revealed.
            if (!unlocks.Has(Feature.Accounts))
            {
                return "Funds";
            }

            Accounts accounts = daily.Forecast();
            if (accounts.Protection == 0 && accounts.Business == 0 && accounts.Upkeep == 0)
            {
                return "Funds\nNothing is paid or owed at midnight.";
            }

            List<string> lines = ["Funds", "At midnight:"];
            if (accounts.Protection > 0)
            {
                lines.Add($"Protection  +{accounts.Protection.AsFunds}");
            }

            if (accounts.Business > 0)
            {
                lines.Add($"Businesses  +{accounts.Business.AsFunds}");
            }

            if (accounts.Upkeep > 0)
            {
                lines.Add($"Rent and upkeep  -{accounts.Upkeep.AsFunds}");
            }

            lines.Add($"In all  {(accounts.Net < 0 ? "-" : "+")}{Math.Abs(accounts.Net).AsFunds}");
            if (session.State.Cult.Funds + accounts.Net < 0)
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
            List<string> lines = ["Supplies", session.State.Cult.Works.Contains(PublicWork.SoupKitchen) ? "The soup kitchen feeds the faithful." : accounts.SuppliesUsed == 0 ? "Too few followers to need feeding." : $"The faithful eat {accounts.SuppliesUsed}{Icon.Supplies.Glyph} a night."];
            if (accounts.SuppliesGained > 0)
            {
                lines.Add($"{accounts.SuppliesGained}{Icon.Supplies.Glyph} arrive each night.");
            }

            int shortfall = accounts.SuppliesUsed - accounts.SuppliesGained;
            if (shortfall > 0)
            {
                // What arrives overnight is on the table before anybody eats.
                int nights = stock / shortfall;
                lines.Add(nights == 0 ? "Not enough for tonight." : $"Enough for {nights} {(nights == 1 ? "night" : "nights")}.");
            }

            // Scavenging is not spoken of before it can be ordered.
            lines.Add(session.State.Cult.ReputationLevel >= 4 ? "More from Scavenge Materials and Search the Trash (Duties)." : "More from Search the Trash (Duties).");

            return string.Join('\n', lines);
        }
    }

    /// <inheritdoc />
    public string Essence
    {
        get
        {
            CultState cult = session.State.Cult;
            List<string> lines = ["Dark essence", "Spells, promotions and some missions use it."];
            int nightly = daily.Forecast().EssenceGained;
            if (nightly > 0)
            {
                lines.Add($"{nightly}{Icon.Essence.Glyph} gathers each night.");
            }

            // Neither the rite nor the reagents are spoken of before they can be had.
            if (cult.DarkLevel < 1)
            {
                lines.Add("The first offering brings some.");
            }
            else
            {
                lines.Add(cult.ReputationLevel >= 9 ? "More from the Midnight Rite (Missions) and Gather Reagents (Duties)." : "More from the Midnight Rite (Missions).");
            }

            return string.Join('\n', lines);
        }
    }

    /// <inheritdoc />
    public string Heat
        => string.Join('\n', "Police attention", $"Fades by {daily.Forecast().Cooling:0}{Icon.Heat.Glyph} each night.", $"At {police.Watchful}, detectives may arrest a follower overnight.", $"At {police.Raiding}, they raid your home at {police.RaidHour}:00, though never two evenings running. A raid, fought off or not, cools it by {police.Cooled}.", session.State.Cult.Relics.Contains(Relic.BlackCodex) ? $"Your people meet a raid at the door. Lose, and your defenders are jailed or laid up and {(int)(police.Seized * 100)}% of your {Icon.Funds.Glyph} are seized." : $"A raid seizes {(int)(police.Seized * 100)}% of your {Icon.Funds.Glyph} and arrests two.");

    /// <inheritdoc />
    public string Mending
    {
        get
        {
            int level = session.State.Cult.ReputationLevel;
            string gatherings = level >= 5 ? ", as do meetings and vigils" : level >= 4 ? ", as do meetings" : string.Empty;
            // There is nothing to order until missions open.
            return level >= 4 ? $"Errands you order that go well raise it{gatherings}. A failed one costs those sent some, and an offering costs everyone left." : "A day fed and out of trouble raises it.";
        }
    }

    /// <inheritdoc />
    public string Loyalty
    {
        get
        {
            string heading = "Followers and the room your home has";
            // Nightly matters are not spoken of until they have been revealed.
            if (!unlocks.Has(Feature.Accounts) || flock.Count == 0)
            {
                return heading;
            }

            Mood mood = daily.Spirits();
            List<string> lines = [heading, $"Loyalty at midnight  {mood.Change:+0;-0;0}"];
            lines.AddRange(mood.Causes.Select(cause => $"  {cause.Cause}  {cause.Pull:+0;-0}"));
            Person lowest = session.State.Followers.MinBy(person => person.Loyalty)!;
            lines.Add($"Least loyal: {lowest.Name}, {(int)lowest.Loyalty}%");
            if (flock.Wavering > 0)
            {
                lines.Add($"Wavering (under {flock.Shaky}%): {flock.Wavering}");
            }

            lines.Add($"Under {daily.Breaking}% at midnight they leave.");
            int leaving = session.State.Followers.Count(person => person.Loyalty + mood.Change < daily.Breaking);
            if (leaving > 0)
            {
                lines.Add($"Will leave tonight as things stand: {leaving}");
            }

            lines.Add(Mending);
            return string.Join('\n', lines);
        }
    }
}
