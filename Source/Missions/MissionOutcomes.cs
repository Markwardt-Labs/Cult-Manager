namespace Markwardt.CultManager;

/// <summary>
/// What a finished mission does to the cult and the town.
/// </summary>
internal interface IMissionOutcomes
{
    /// <summary>
    /// Applies the result of a mission.
    /// </summary>
    /// <param name="mission">The mission.</param>
    /// <param name="success">Whether it succeeded.</param>
    void Apply(Mission mission, bool success);
}

/// <inheritdoc />
internal sealed class MissionOutcomes(IGameSession session, IMissionCatalog catalog, IFlock flock, IPreaching preaching, INewsFeed news, ISignals signals, IDice dice, IRecruiting recruiting, IHoldings holdings, IDarkArts arts, IUnlocks unlocks, INeeds needs, IReputation reputation) : IMissionOutcomes
{
    private readonly int rescued = 20;
    private readonly int vaultDays = 3;
    private readonly int bruisedDays = 3;
    private readonly int patrolHours = 12;
    private readonly Dictionary<MissionKind, Deed> deeds = new()
    {
        [MissionKind.Meeting] = Deed.Meeting,
        [MissionKind.Vigil] = Deed.Vigil,
        [MissionKind.Burglary] = Deed.Burglary,
        [MissionKind.Racket] = Deed.Racket,
        [MissionKind.Smuggling] = Deed.Smuggling,
        [MissionKind.BankJob] = Deed.BankJob,
        [MissionKind.StealCodex] = Deed.Codex,
        [MissionKind.Offering] = Deed.Offering,
        [MissionKind.MidnightRite] = Deed.MidnightRite,
        [MissionKind.Ambush] = Deed.Ambush,
        [MissionKind.Curse] = Deed.Curse,
        [MissionKind.StormPrecinct] = Deed.StormPrecinct,
        [MissionKind.Blackmail] = Deed.Blackmail,
        [MissionKind.RaiseBillboard] = Deed.Billboard,
        [MissionKind.Rally] = Deed.Rally,
        [MissionKind.Election] = Deed.Election,
        [MissionKind.FinalRite] = Deed.FinalRite,
    };

    /// <inheritdoc />
    public void Apply(Mission mission, bool success)
    {
        MissionDefinition definition = catalog.Get(mission.Kind);
        GameState state = session.State;
        CultState cult = state.Cult;
        List<Person> team = [.. mission.Members.Select(id => state.People[id])];
        string place = mission.Site >= 0 ? session.Town.Sites[mission.Site].Name : string.Empty;
        (int Funds, int Supplies, int Pamphlets, int Essence, double Heat) before = (cult.Funds, cult.Supplies, cult.Pamphlets, cult.Essence, cult.Heat);
        cult.Heat = Math.Clamp(cult.Heat + (definition.Heat * (success || definition.Fight ? 1 : 2) * state.Wariness.Notice), 0, 100);

        int depth = cult.DarkLevel;
        string report = Resolve(mission, team, success);
        if (success && deeds.TryGetValue(mission.Kind, out Deed deed) && Counts(mission, depth))
        {
            reputation.Earn(deed, team.FirstOrDefault() ?? state.Prophet);
        }

        if (team.Count > 0)
        {
            Show(team[0], before);
        }

        news.Post($"{definition.Name} ({place}): {report}", success ? Tone.Good : Tone.Bad, site: mission.Site);
        if (mission.Site >= 0)
        {
            signals.Show(definition.Fight ? EffectKind.Hit : success ? EffectKind.Whisper : EffectKind.Smoke, session.Town.Sites[mission.Site].Entrance.Center);
        }

        foreach (Person person in team)
        {
            signals.Show(person, success ? Bubble.Heart : Bubble.Anger);
        }

        signals.Play(success ? Cue.Success : Cue.Failure);

        foreach (Person person in team.Where(person => person.IsFollower || person.IsProphet))
        {
            if (success && !definition.Certain)
            {
                flock.Train(person, definition.Skill);
            }

            if (!person.IsProphet)
            {
                person.Loyalty = Math.Clamp(person.Loyalty + (success ? 2 : -4), 0, 100);
            }
        }

        // A crime gone wrong may end in handcuffs. A fight settles its own prisoners.
        if (!success && definition.Crime && !definition.Fight)
        {
            foreach (Person person in team.Where(_ => dice.Chance(0.25)))
            {
                flock.Jail(person, person.IsProphet ? 0.4 : 1.5);
            }
        }
    }

    // A gathering nobody came to, an offering refused, or a precinct stormed before, does nothing for anybody's name.
    private bool Counts(Mission mission, int depth)
        => mission.Kind switch
        {
            MissionKind.Meeting or MissionKind.Vigil => mission.Guests.Any(id => session.State.People[id].At == mission.Site),
            MissionKind.Offering => session.State.Cult.DarkLevel > depth,
            MissionKind.StormPrecinct => session.State.Cult.Count(Counter.PrecinctStormed) <= 1,
            _ => true,
        };

    // What an order brought in, and the attention it drew, rises from whoever led it.
    private void Show(Person leader, (int Funds, int Supplies, int Pamphlets, int Essence, double Heat) before)
    {
        CultState cult = session.State.Cult;
        (int Change, Icon Icon)[] gains = [(cult.Funds - before.Funds, Icon.Funds), (cult.Supplies - before.Supplies, Icon.Supplies), (cult.Pamphlets - before.Pamphlets, Icon.Pamphlets), (cult.Essence - before.Essence, Icon.Essence)];
        foreach ((int change, Icon icon) in gains.Where(gain => gain.Change > 0))
        {
            signals.Float(leader, $"+{change.Figure}{icon.Glyph}", Tone.Good);
        }

        int attention = (int)Math.Round(cult.Heat - before.Heat);
        if (attention != 0 && unlocks.Has(Feature.Heat))
        {
            signals.Float(leader, $"{attention:+0;-0}{Icon.Heat.Glyph}", attention > 0 ? Tone.Bad : Tone.Good);
        }
    }

    private string Resolve(Mission mission, List<Person> team, bool success)
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        MissionDefinition definition = catalog.Get(mission.Kind);
        double charm = 1 + ((team.Count == 0 ? 0 : team.Max(person => person.Level(Skill.Charm)) - 2) * 0.1);
        Site? site = mission.Site >= 0 ? session.Town.Sites[mission.Site] : null;
        int hands = team.Count;
        switch (mission.Kind)
        {
            case MissionKind.Meeting:
                {
                    List<Person> guests = [.. mission.Guests.Select(id => state.People[id]).Where(person => person.At == mission.Site)];
                    preaching.Preach(guests, 15 * charm * (holdings.Controls(SiteKind.Church) ? 1.5 : 1), Bubble.Eye, 100);
                    foreach (Person follower in state.Followers)
                    {
                        follower.Loyalty = Math.Min(100, follower.Loyalty + 6);
                    }

                    if (guests.Count > 0)
                    {
                        cult.Tally(Counter.Meetings);
                    }

                    return guests.Count == 1 ? "1 curious guest attended." : $"{guests.Count} curious guests attended.";
                }

            case MissionKind.Vigil:
                {
                    List<Person> guests = [.. mission.Guests.Select(id => state.People[id]).Where(person => person.At == mission.Site)];
                    int before = flock.Count;
                    foreach (Person guest in guests)
                    {
                        signals.Show(guest, Bubble.Eye);
                        recruiting.Wash(guest, 30 * needs.Devotion(guest));
                        guest.NextRitual = state.Minutes + 360;
                    }

                    foreach (Person follower in state.Followers)
                    {
                        follower.Loyalty = Math.Min(100, follower.Loyalty + 4);
                    }

                    if (guests.Count > 0)
                    {
                        cult.Tally(Counter.Vigils);
                    }

                    return $"{guests.Count} kept the vigil; {flock.Count - before} joined you.";
                }

            case MissionKind.Collection:
                return Earn(state.Followers.Where(person => person.JailedUntil <= state.Minutes).Sum(_ => dice.Range(20, 45)) + dice.Range(15, 40));
            case MissionKind.Burglary:
                {
                    if (!success)
                    {
                        return "The dog woke the street.";
                    }

                    List<Person> residents = [.. state.People.Where(person => person.Home == mission.Site)];
                    double wealth = residents.Count == 0 ? 2 : residents.Average(person => person.Wealth);
                    int funds = Loot((int)(dice.Range(2400, 4400) * (0.6 + (wealth * 0.4))));
                    int supplies = dice.Range(2, 5);
                    cult.Funds += funds;
                    cult.Supplies += supplies;
                    cult.Tally(Counter.Burglaries);
                    signals.Play(Cue.Coin);
                    return $"{funds.AsFunds} and {supplies}{Icon.Supplies.Glyph}.";
                }

            case MissionKind.Bail:
            case MissionKind.Jailbreak:
                {
                    if (!success)
                    {
                        return "The bars hold.";
                    }

                    List<Person> freed = Release();
                    string walk = freed.Count == 1 ? "1 walks free" : $"{freed.Count} walk free";
                    if (mission.Kind == MissionKind.Bail)
                    {
                        return $"{walk}.";
                    }

                    foreach (Person follower in freed.Where(person => person.IsFollower))
                    {
                        follower.Loyalty = Math.Min(100, follower.Loyalty + rescued);
                    }

                    return $"{walk}, and will not forget who came for them.";
                }

            case MissionKind.Racket:
                if (!success || site is null)
                {
                    return "The owner calls your bluff.";
                }

                cult.Protected.Add(site.Id);
                cult.Funds += site.Type.Protection;
                return $"They will pay {site.Type.Protection.AsFunds} a day.";
            case MissionKind.Smuggling:
                return success ? Earn((int)((dice.Range(135000, 225000) + (18000 * hands)) * (holdings.Controls(SiteKind.Warehouse) ? 1.5 : 1))) : "The shipment is lost.";
            case MissionKind.BankJob:
                // Opened or not, it is days before there is anything worth coming back for.
                cult.VaultDay = state.Day + vaultDays;
                return success ? Earn(dice.Range(840000, 1260000)) : "The alarm rings before the vault opens.";
            case MissionKind.StealCodex:
                if (!success)
                {
                    return "The grate would not give.";
                }

                cult.Relics.Add(Relic.BlackCodex);
                return "The Black Codex is yours. Its pages turn by themselves.";
            case MissionKind.MidnightRite:
                {
                    if (!success)
                    {
                        cult.Essence += 3;
                        return $"The candles gutter. Only a trickle of {Icon.Essence.Glyph} comes.";
                    }

                    double essence = dice.Range(13, 19) + (team.Sum(person => person.Level(Skill.Occult)) * 0.6);
                    essence *= cult.Upgrades.Contains(Upgrade.RitualChamber) ? 1.5 : 1;
                    cult.Essence += (int)essence;
                    cult.Tally(Counter.Rituals);
                    signals.Show(EffectKind.Summon, session.State.Prophet.Position);
                    return $"Something answers: {(int)essence}{Icon.Essence.Glyph}.";
                }

            case MissionKind.Curse:
                if (!success || site is null)
                {
                    return "The curse slides off.";
                }

                cult.Tally(Counter.Hexes);
                cult.Heat = Math.Max(0, cult.Heat - 15);
                signals.Show(EffectKind.Hex, site.Entrance.Center);
                return "Rot sets in. Your enemies are distracted.";
            case MissionKind.Ambush:
                cult.PatrolsOutAt = state.Minutes + (patrolHours * 60);
                if (!success)
                {
                    return "The ambush fails.";
                }

                cult.Supplies += 6;
                cult.RaidsHeldTo = state.Day + bruisedDays;
                return $"{Earn(dice.Range(6000, 14000))} The police will not raid before day {cult.RaidsHeldTo}.";
            case MissionKind.StormPrecinct:
                if (!success)
                {
                    return "The precinct holds.";
                }

                cult.Tally(Counter.PrecinctStormed);
                Release();
                cult.Heat = Math.Min(cult.Heat, 35);
                cult.Funds += 60000;
                return "The precinct is yours for a night. The evidence burns.";
            case MissionKind.Blackmail:
                {
                    if (!success)
                    {
                        return "They threaten to call the state police.";
                    }

                    if (state.NextOfficial is not Person official)
                    {
                        return "There is nobody left to squeeze.";
                    }

                    cult.Blackmailed.Add(official.Id);
                    cult.Funds += dice.Range(10000, 30000);
                    return $"{official.Name} will do as you say.";
                }

            case MissionKind.RaiseBillboard:
                if (site is null)
                {
                    return "No board.";
                }

                cult.Billboards.Add(site.Id);
                preaching.Sway(state.People.Skip(1), 2);
                return "Your sign watches over the highway.";
            case MissionKind.Election:
                if (!success)
                {
                    return "The count goes against you. Try again.";
                }

                cult.ElectionWon = true;
                cult.Tally(Counter.Elections);
                return "Your candidate takes the mayor's chair.";
            case MissionKind.Rally:
                {
                    int reached = preaching.Preach(preaching.Audience(mission.Site, 60), 20 * charm, Bubble.Eye);
                    preaching.Sway(state.People.Skip(1), 4);
                    return $"{reached} filled the square. The whole town talks of it.";
                }

            case MissionKind.Offering:
                {
                    int level = cult.DarkLevel;
                    arts.Offer(mission.Guests);
                    return cult.DarkLevel > level ? "The floor drinks. You rise knowing more." : "The offering was refused.";
                }

            case MissionKind.FinalRite:
                cult.Tally(Counter.FinalRites);
                signals.Show(EffectKind.Summon, site?.Center ?? Vector2.Zero);
                return "The sky opens its eye. The town is yours.";
            default:
                return "Done.";
        }
    }

    private int Loot(int funds)
        => (int)(funds * (holdings.Controls(SiteKind.PawnShop) ? 1.5 : 1));

    private string Earn(int funds)
    {
        session.State.Cult.Funds += funds;
        signals.Play(Cue.Coin);
        return $"{funds.AsFunds}.";
    }

    private List<Person> Release()
    {
        List<Person> jailed = [.. session.State.People.Where(person => (person.IsFollower || person.IsProphet) && person.JailedUntil > session.State.Minutes)];
        foreach (Person person in jailed)
        {
            person.JailedUntil = 0;
            person.Goal = -1;
        }

        return jailed;
    }
}
