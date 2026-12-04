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
internal sealed class MissionOutcomes(IGameSession session, IMissionCatalog catalog, IFlock flock, ICrowds crowds, IJournal journal, ISignals signals, IDice dice) : IMissionOutcomes
{
    /// <inheritdoc />
    public void Apply(Mission mission, bool success)
    {
        MissionDefinition definition = catalog.Get(mission.Kind);
        GameState state = session.State;
        CultState cult = state.Cult;
        List<Person> team = [.. mission.Members.Select(id => state.People[id])];
        string place = mission.Site >= 0 ? session.Town.Sites[mission.Site].Name : mission.Target >= 0 ? state.People[mission.Target].Name : string.Empty;
        cult.Heat = Math.Clamp(cult.Heat + (definition.Heat * (success || definition.Fight ? 1 : 2)), 0, 100);

        string report = Resolve(mission, team, success);
        journal.Write($"{definition.Name} ({place}): {report}", success ? Tone.Good : Tone.Bad);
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

    private string Resolve(Mission mission, List<Person> team, bool success)
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        double charm = 1 + ((team.Count == 0 ? 0 : team.Max(person => person.Level(Skill.Charm)) - 2) * 0.1);
        Site? site = mission.Site >= 0 ? session.Town.Sites[mission.Site] : null;
        int hands = team.Count;
        switch (mission.Kind)
        {
            case MissionKind.Pamphlets:
                {
                    int reached = Preach(Audience(mission.Site, 4 + (3 * hands)), (success ? 18 : 7) * charm, Bubble.Pamphlet);
                    int tips = success ? dice.Range(2, 7) * hands : 0;
                    cult.Money += tips;
                    cult.Tally(Counter.PamphletRuns);
                    return $"{reached} took a pamphlet; ${tips} in tips.";
                }

            case MissionKind.HaveAWord:
                {
                    Person target = state.People[mission.Target];
                    signals.Show(target, success ? Bubble.Eye : Bubble.Anger);
                    flock.Sway(target, (success ? 32 : 8) * charm);
                    return target.IsFollower ? "A new believer." : success ? $"{target.Name} is listening ({(int)target.Conviction}% convinced)." : $"{target.Name} brushes you off.";
                }

            case MissionKind.Panhandle:
                {
                    int money = success ? dice.Range(10, 20) * hands : dice.Range(2, 6);
                    return Earn(money);
                }

            case MissionKind.Print:
                cult.Pamphlets += 30;
                return "30 fresh pamphlets.";
            case MissionKind.DumpsterDive:
                return Gather(success ? dice.Range(3, 5) + hands - 1 : 1);
            case MissionKind.Sermon:
                {
                    int reached = Preach(Audience(mission.Site, 30), (success ? 15 : 5) * charm, Bubble.Question);
                    int money = success ? dice.Range(1, 3) * reached : 0;
                    cult.Money += money;
                    return $"{reached} heard you out; ${money} in the hat.";
                }

            case MissionKind.DoorKnocking:
                {
                    List<Person> home = [.. crowds.Inside(mission.Site).Where(person => !person.IsFollower && !person.IsProphet)];
                    if (home.Count == 0)
                    {
                        return "Nobody answered.";
                    }

                    Preach(home, (success ? 17 : 5) * charm, Bubble.Question);
                    return $"{home.Count} listened at the door.";
                }

            case MissionKind.Meeting:
                {
                    List<Person> guests = [.. mission.Guests.Select(id => state.People[id]).Where(person => person.At == mission.Site)];
                    Preach(guests, 26 * charm, Bubble.Eye);
                    foreach (Person follower in state.Followers)
                    {
                        follower.Loyalty = Math.Min(100, follower.Loyalty + 6);
                    }

                    cult.Tally(Counter.Meetings);
                    return $"{guests.Count} curious guests attended.";
                }

            case MissionKind.OddJobs:
                return Earn(success ? dice.Range(22, 34) * hands : dice.Range(6, 10) * hands);
            case MissionKind.Collection:
                cult.LastCollectionDay = state.Day;
                return Earn(state.Followers.Sum(_ => dice.Range(5, 11)) + dice.Range(4, 10));
            case MissionKind.BakeSale:
                {
                    Preach(Audience(mission.Site, 6), success ? 9 : 2, Bubble.Question);
                    return Earn(success ? dice.Range(40, 70) + (team.Sum(person => person.Level(Skill.Charm)) * 6) : 12);
                }

            case MissionKind.Scavenge:
                return Gather(success ? dice.Range(6, 9) + (2 * (hands - 1)) : 2);
            case MissionKind.NightRecruiting:
                {
                    int reached = Preach(Audience(mission.Site, 3 + (2 * hands)), (success ? 24 : 6) * charm, Bubble.Eye);
                    return reached == 0 ? "The place was empty." : $"{reached} poured their hearts out.";
                }

            case MissionKind.Shoplift:
                if (!success)
                {
                    return "Caught with full pockets.";
                }

                cult.Tally(Counter.PettyCrimes);
                cult.Money += dice.Range(8, 25);
                return Gather(dice.Range(4, 8));
            case MissionKind.Pickpocket:
                if (!success)
                {
                    return "A hand was slapped and a cry went up.";
                }

                cult.Tally(Counter.PettyCrimes);
                return Earn((int)(dice.Range(30, 75) * (1 + (0.4 * (hands - 1)))));
            case MissionKind.Burglary:
                {
                    if (!success)
                    {
                        return "The dog woke the street.";
                    }

                    List<Person> residents = [.. state.People.Where(person => person.Home == mission.Site)];
                    double wealth = residents.Count == 0 ? 2 : residents.Average(person => person.Wealth);
                    int money = (int)(dice.Range(60, 110) * (0.6 + (wealth * 0.4)));
                    int supplies = dice.Range(2, 5);
                    cult.Money += money;
                    cult.Supplies += supplies;
                    cult.Tally(Counter.Burglaries);
                    signals.Play(Cue.Coin);
                    return $"${money} and {supplies} supplies.";
                }

            case MissionKind.Bail:
            case MissionKind.Jailbreak:
                return success ? $"{Release()} walk free." : "The bars hold.";
            case MissionKind.Racket:
                if (!success || site is null)
                {
                    return "The owner calls your bluff.";
                }

                cult.Protected.Add(site.Id);
                cult.Money += site.Type.Protection;
                return $"They will pay ${site.Type.Protection} a day.";
            case MissionKind.TakeOver:
                if (!success || site is null)
                {
                    cult.Money += site?.Type.Price ?? 0;
                    return "The owner will not sell. Your money comes back.";
                }

                cult.Protected.Remove(site.Id);
                cult.Owned.Add(site.Id);
                return $"The deed is yours: ${site.Type.Income} a day.";
            case MissionKind.Smuggling:
                return success ? Earn(dice.Range(450, 750) + (60 * hands)) : "The shipment is lost.";
            case MissionKind.BankJob:
                return success ? Earn(dice.Range(2800, 4200)) : "The alarm rings before the vault opens.";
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
                        return "The candles gutter. Only a trickle of essence comes.";
                    }

                    double essence = dice.Range(13, 19) + (team.Sum(person => person.Level(Skill.Occult)) * 0.6);
                    essence *= cult.Upgrades.Contains(Upgrade.RitualChamber) ? 1.5 : 1;
                    cult.Essence += (int)essence;
                    cult.Tally(Counter.Rituals);
                    signals.Show(EffectKind.Summon, session.State.Prophet.Position);
                    return $"Something answers: {(int)essence} essence.";
                }

            case MissionKind.Reagents:
                {
                    int essence = success ? dice.Range(4, 8) + hands : 1;
                    cult.Essence += essence;
                    return $"{essence} essence from grave soil.";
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
                if (!success)
                {
                    return "The ambush fails.";
                }

                cult.Supplies += 6;
                return Earn(dice.Range(60, 140));
            case MissionKind.StormPrecinct:
                if (!success)
                {
                    return "The precinct holds.";
                }

                cult.Tally(Counter.PrecinctStormed);
                Release();
                cult.Heat = 35;
                cult.Money += 600;
                return "The precinct is yours for a night. The evidence burns.";
            case MissionKind.Blackmail:
                {
                    if (!success)
                    {
                        return "They threaten to call the state police.";
                    }

                    Person? official = state.People.FirstOrDefault(person => person.Role is Role.Councillor or Role.Mayor && !cult.Blackmailed.Contains(person.Id) && !person.IsFollower);
                    if (official is null)
                    {
                        return "There is nobody left to squeeze.";
                    }

                    cult.Blackmailed.Add(official.Id);
                    cult.Money += dice.Range(100, 300);
                    return $"{official.Name} will do as you say.";
                }

            case MissionKind.SeizeRadio:
            case MissionKind.BuyNewspaper:
                if (!success || site is null)
                {
                    cult.Money += catalog.Get(mission.Kind).Money;
                    return "The deal falls through. Your money comes back.";
                }

                cult.Owned.Add(site.Id);
                cult.Voices++;
                return $"{site.Name} speaks for you now.";
            case MissionKind.RaiseBillboard:
                if (site is null)
                {
                    return "No board.";
                }

                cult.Billboards.Add(site.Id);
                Preach([.. state.People.Skip(1)], 2, null);
                return "The Eye watches the highway.";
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
                    int reached = Preach(Audience(mission.Site, 60), 20 * charm, Bubble.Eye);
                    Preach([.. state.People.Skip(1)], 4, null);
                    return $"{reached} filled the square. The whole town talks of it.";
                }

            case MissionKind.FinalRite:
                cult.Tally(Counter.FinalRites);
                signals.Show(EffectKind.Summon, site?.Center ?? Vector2.Zero);
                return "The sky opens its eye. The town is yours.";
            default:
                return "Done.";
        }
    }

    private List<Person> Audience(int site, int most)
        => [.. crowds.Near(site).Where(person => !person.IsFollower && !person.IsProphet).OrderByDescending(person => person.Susceptibility).Take(most)];

    private int Preach(List<Person> people, double amount, Bubble? bubble)
    {
        foreach (Person person in people.Where(person => !person.IsFollower && !person.IsProphet))
        {
            if (bubble is Bubble shown)
            {
                signals.Show(person, shown);
            }

            flock.Sway(person, amount);
        }

        return people.Count;
    }

    private string Earn(int money)
    {
        session.State.Cult.Money += money;
        signals.Play(Cue.Coin);
        return $"${money}.";
    }

    private string Gather(int supplies)
    {
        session.State.Cult.Supplies += supplies;
        return $"{supplies} supplies.";
    }

    private int Release()
    {
        List<Person> jailed = [.. session.State.People.Where(person => (person.IsFollower || person.IsProphet) && person.JailedUntil > session.State.Minutes)];
        foreach (Person person in jailed)
        {
            person.JailedUntil = 0;
            person.Goal = -1;
        }

        return jailed.Count;
    }
}
