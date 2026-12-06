namespace Markwardt.CultManager;

/// <summary>
/// Weighs a team against a mission as things stand in town right now.
/// </summary>
internal interface IMissionOdds
{
    /// <summary>
    /// Estimates the chance of success.
    /// </summary>
    /// <param name="mission">The mission.</param>
    /// <param name="site">The target place, or -1.</param>
    /// <param name="members">The team.</param>
    /// <returns>The chance.</returns>
    Odds Estimate(MissionDefinition mission, int site, IReadOnlyList<int> members);
}

/// <inheritdoc />
internal sealed class MissionOdds(IGameSession session, ICrowds crowds, IHoldings holdings, IWeather weather, IPoliceWork police) : IMissionOdds
{
    /// <inheritdoc />
    public Odds Estimate(MissionDefinition mission, int site, IReadOnlyList<int> members)
    {
        GameState state = session.State;
        if (mission.Certain)
        {
            return new Odds { Percent = 100, Factors = [] };
        }

        if (mission.Fight)
        {
            return new Odds { Percent = 0, Factors = [new Factor("Decided by the fight", 0)] };
        }

        if (mission.Kind == MissionKind.Election)
        {
            return Election(members);
        }

        List<Factor> factors = [new Factor("Base", 55, "What it comes to before the team is counted.")];
        List<int> levels = [.. members.Select(id => state.People[id].Level(mission.Skill)).OrderDescending()];
        double strength = levels.Count == 0 ? 0 : levels[0] + (levels.Skip(1).Sum() * 0.35);
        factors.Add(new Factor($"Team {mission.Skill.ToString().ToLowerInvariant()}", (int)Math.Round((strength - mission.Difficulty) * 10), $"The ablest counts in full and each of the rest for a third. A strength of {mission.Difficulty} adds nothing, and every point above or below is worth 10%."));
        if (site >= 0 && mission.Skill == Skill.Stealth && mission.Crime && state.IsNight)
        {
            factors.Add(new Factor("Cover of night", 12));
        }

        if (mission.Skill == Skill.Stealth && mission.Crime && weather.Now != Sky.Clear)
        {
            factors.Add(weather.Now == Sky.Fog ? new Factor("Fog", 12) : new Factor("Rain keeps heads down", 8));
        }

        if (mission.Kind == MissionKind.Burglary && site >= 0)
        {
            int inside = crowds.Inside(site).Count(person => !person.IsFollower && !person.IsProphet);
            factors.Add(inside == 0 ? new Factor("Nobody home", 18) : new Factor($"{inside} at home", -Math.Min(35, inside * 9)));
        }

        if (mission.Crime && site >= 0)
        {
            int officers = crowds.Near(site).Count(person => person.Role == Role.Officer && !person.IsFollower);
            if (officers > 0 && mission.Kind != MissionKind.Jailbreak && mission.Kind != MissionKind.Curse)
            {
                factors.Add(new Factor("Police nearby", -Math.Min(30, officers * 15)));
            }

            if (state.Cult.Heat >= police.Watchful)
            {
                factors.Add(new Factor("The town is on edge", -10));
            }
        }

        if (state.Cult.Patron == Patron.ManyEyed && mission.Skill == Skill.Stealth)
        {
            factors.Add(new Factor("The Many-Eyed watches", 8));
        }

        if (members.Any(id => state.People[id].Role == Role.Banker) && mission.Kind == MissionKind.BankJob)
        {
            factors.Add(new Factor("Inside man", 15, "A banker among you knows the vault."));
        }

        if (members.Any(id => state.People[id].Role == Role.Librarian) && mission.Kind == MissionKind.StealCodex)
        {
            factors.Add(new Factor("A librarian's key", 20, "A librarian among you can open the stacks."));
        }

        if (holdings.Controls(SiteKind.AutoShop) && mission.Kind is MissionKind.Burglary or MissionKind.BankJob)
        {
            factors.Add(new Factor("Getaway cars", 12));
        }

        if (holdings.Controls(SiteKind.Library) && mission.Kind == MissionKind.StealCodex)
        {
            factors.Add(new Factor("The library is yours", 20));
        }

        return new Odds { Percent = Math.Clamp(factors.Sum(factor => factor.Percent), 5, 97), Factors = factors };
    }

    private Odds Election(IReadOnlyList<int> members)
    {
        GameState state = session.State;
        List<Factor> factors =
        [
            new Factor("Base", 30),
            // Half the town is what it takes to break even: less counts against.
            new Factor(Icon.Support.Glyph, ((int)state.Support - 50) * 2),
            new Factor("Officials in your pocket", state.OfficialsHeld * 6),
            new Factor("Campaign team", Math.Min(15, members.Sum(id => state.People[id].Level(Skill.Charm)) / 6)),
        ];
        return new Odds { Percent = Math.Clamp(factors.Sum(factor => factor.Percent), 5, 97), Factors = factors };
    }
}
