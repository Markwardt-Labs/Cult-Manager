namespace Markwardt.CultManager;

/// <summary>
/// Counts what the cult does toward its reputation.
/// </summary>
internal interface IReputation
{
    /// <summary>
    /// Tells how much reputation a deed earns at the cult's level.
    /// </summary>
    /// <param name="deed">What is done.</param>
    /// <returns>The reputation, or 0 when the deed does not count at this level.</returns>
    int Worth(Deed deed);

    /// <summary>
    /// Earns the reputation a deed is worth, up to what the level needs.
    /// </summary>
    /// <param name="deed">What was done.</param>
    /// <param name="actor">Who did it, over whom the gain is shown, or null.</param>
    void Earn(Deed deed, Person? actor = null);

    /// <summary>
    /// Tells whether a deed can never be done again, there being nothing left to do it to.
    /// </summary>
    /// <param name="deed">The deed.</param>
    /// <returns>Whether it is used up.</returns>
    bool Exhausted(Deed deed);

    /// <summary>
    /// Credits a deed to the cult's standing in the city, wherever the cult is: a raid on the valley beaten off counts there.
    /// </summary>
    /// <param name="deed">The deed.</param>
    /// <param name="actor">Who did it, shown rising.</param>
    void EarnStanding(Deed deed, Person? actor = null);

    /// <summary>
    /// Tells whether a deed earns its points every time it is done, not just once.
    /// </summary>
    /// <param name="deed">The deed.</param>
    /// <returns>Whether it repeats.</returns>
    bool Repeats(Deed deed);
}

/// <inheritdoc />
internal sealed class Reputation(IGameSession session, IReputationCatalog levels, ISanctumCatalog sanctums, ISignals signals) : IReputation
{
    /// <inheritdoc />
    public int Worth(Deed deed)
        => levels.Step(session.State.Level).Sources.FirstOrDefault(source => source.Deed == deed)?.Points ?? 0;

    /// <inheritdoc />
    public void Earn(Deed deed, Person? actor = null)
    {
        CultState cult = session.State.Cult;
        int gain = Math.Min(Worth(deed), levels.Step(session.State.Level).Needed - session.State.Points);
        if (session.State.Finished || gain <= 0)
        {
            return;
        }

        session.State.Points += gain;
        if (actor is not null)
        {
            signals.Float(actor, $"+{gain} reputation", Tone.Good);
        }
    }

    /// <inheritdoc />
    public void EarnStanding(Deed deed, Person? actor = null)
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        ReputationStep step = levels.Standing[Math.Clamp(cult.CityLevel, 1, levels.Standing.Count) - 1];
        int gain = Math.Min(step.Sources.FirstOrDefault(source => source.Deed == deed)?.Points ?? 0, step.Needed - cult.CityPoints);
        if (gain <= 0 || (state.Locale == Locale.City && state.Finished))
        {
            return;
        }

        cult.CityPoints += gain;
        if (actor is not null)
        {
            signals.Float(actor, $"+{gain} standing", Tone.Good);
        }
    }

    /// <inheritdoc />
    public bool Repeats(Deed deed)
        => deed is not (Deed.MoveIn or Deed.Codex or Deed.Election or Deed.FinalRite or Deed.StormPrecinct or Deed.Purge);

    /// <inheritdoc />
    public bool Exhausted(Deed deed)
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        return deed switch
        {
            // The grandest home on offer at this level is already theirs.
            Deed.MoveIn => cult.SanctumLevel >= sanctums.Levels.Last(home => home.ReputationLevel <= cult.ReputationLevel).Level,
            Deed.Codex => cult.Relics.Contains(Relic.BlackCodex),
            Deed.Offering => cult.DarkLevel >= 4,
            // A precinct whose head follows is not stormed.
            Deed.StormPrecinct => state.Controlled.Any(site => session.Town.Sites[site].Kind == SiteKind.PoliceStation),
            Deed.Blackmail => state.NextOfficial is null,
            Deed.Billboard => session.Town.AllOf(SiteKind.Billboard).All(site => cult.Billboards.Contains(site.Id)),
            Deed.GoodWorks => Enum.GetValues<PublicWork>().All(cult.Works.Contains),
            Deed.Election => cult.ElectionWon,
            Deed.Purge => state.Conquest.OrderBroken,
            Deed.Assault => state.Conquest.Rivals.All(rival => rival.Destroyed),
            Deed.Turf => !state.Conquest.Districts.Any(district => district.Owner is Hold.Ashen or Hold.Tide or Hold.Gilded && !district.Broken),
            Deed.Claim => state.Conquest.Districts.Select((district, index) => (district, index)).All(entry => entry.district.Owner == Hold.Cult || (entry.district.Owner == Hold.Order && !(entry.index == 4 && state.OfficialsHeld >= 3))),
            Deed.Defence => state.Conquest.Rivals.All(rival => rival.Destroyed),
            Deed.Scout => !state.Conquest.HasLeads(state.Level),
            _ => false,
        };
    }
}
