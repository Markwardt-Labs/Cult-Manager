namespace Markwardt.CultManager;

/// <summary>
/// Building up the sanctum.
/// </summary>
internal interface IHeadquarters
{
    /// <summary>
    /// Raised when the sanctum grows.
    /// </summary>
    event Action? Rebuilt;

    /// <summary>
    /// Tells why the sanctum cannot move up a level.
    /// </summary>
    /// <returns>The reason, or null if it can.</returns>
    string? ExpandRefusal();

    /// <summary>
    /// Moves up a level if it can.
    /// </summary>
    /// <returns>Whether it did.</returns>
    bool Expand();

    /// <summary>
    /// Tells why a room cannot be fitted.
    /// </summary>
    /// <param name="upgrade">The room.</param>
    /// <returns>The reason, or null if it can.</returns>
    string? FitRefusal(Upgrade upgrade);

    /// <summary>
    /// Fits a room if it can.
    /// </summary>
    /// <param name="upgrade">The room.</param>
    /// <returns>Whether it did.</returns>
    bool Fit(Upgrade upgrade);
}

/// <inheritdoc />
internal sealed class Headquarters(IGameSession session, ISanctumCatalog sanctums, IJournal journal, ISignals signals) : IHeadquarters
{
    /// <inheritdoc />
    public event Action? Rebuilt;

    /// <inheritdoc />
    public string? ExpandRefusal()
    {
        CultState cult = session.State.Cult;
        if (cult.SanctumLevel >= sanctums.Levels.Count)
        {
            return "Your sanctum can grow no further.";
        }

        SanctumLevel next = sanctums.Get(cult.SanctumLevel + 1);
        if (cult.Stage < next.Stage)
        {
            return "The time has not yet come.";
        }

        return Short(next.Money, next.Supplies);
    }

    /// <inheritdoc />
    public bool Expand()
    {
        if (ExpandRefusal() is not null)
        {
            return false;
        }

        CultState cult = session.State.Cult;
        SanctumLevel next = sanctums.Get(cult.SanctumLevel + 1);
        cult.Money -= next.Money;
        cult.Supplies -= next.Supplies;
        cult.SanctumLevel = next.Level;
        journal.Write($"The faithful move into {next.Name}.", Tone.Omen);
        signals.Play(Cue.Stage);
        Rebuilt?.Invoke();
        return true;
    }

    /// <inheritdoc />
    public string? FitRefusal(Upgrade upgrade)
    {
        CultState cult = session.State.Cult;
        UpgradeDefinition definition = sanctums.Upgrades.First(candidate => candidate.Upgrade == upgrade);
        if (cult.Upgrades.Contains(upgrade))
        {
            return "Already built.";
        }

        if (cult.Stage < definition.Stage)
        {
            return "The time has not yet come.";
        }

        if (cult.SanctumLevel < definition.Level)
        {
            return $"Needs {sanctums.Get(definition.Level).Name}.";
        }

        return Short(definition.Money, definition.Supplies);
    }

    /// <inheritdoc />
    public bool Fit(Upgrade upgrade)
    {
        if (FitRefusal(upgrade) is not null)
        {
            return false;
        }

        UpgradeDefinition definition = sanctums.Upgrades.First(candidate => candidate.Upgrade == upgrade);
        session.State.Cult.Money -= definition.Money;
        session.State.Cult.Supplies -= definition.Supplies;
        session.State.Cult.Upgrades.Add(upgrade);
        journal.Write($"The {definition.Name} is ready.", Tone.Good);
        signals.Play(Cue.Coin);
        return true;
    }

    private string? Short(int money, int supplies)
    {
        CultState cult = session.State.Cult;
        if (cult.Money < money)
        {
            return $"Needs ${money}.";
        }

        return cult.Supplies < supplies ? $"Needs {supplies} supplies." : null;
    }
}
