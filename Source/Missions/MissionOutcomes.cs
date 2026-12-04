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
internal sealed class MissionOutcomes(IGameSession session, IMissionCatalog catalog, IFlock flock, ICrowds crowds, IJournal journal, ISignals signals, IDice dice, IRecruiting recruiting, IHoldings holdings, IDarkArts arts, IUnlocks unlocks, IAlmanac almanac, INeeds needs) : IMissionOutcomes
{
    private bool hushed;

    /// <inheritdoc />
    public void Apply(Mission mission, bool success)
    {
        MissionDefinition definition = catalog.Get(mission.Kind);
        GameState state = session.State;
        CultState cult = state.Cult;
        List<Person> team = [.. mission.Members.Select(id => state.People[id])];
        string place = mission.Site >= 0 ? session.Town.Sites[mission.Site].Name : mission.Target >= 0 ? state.People[mission.Target].Name : string.Empty;
        (int Money, int Supplies, int Pamphlets, int Essence, double Heat) before = (cult.Money, cult.Supplies, cult.Pamphlets, cult.Essence, cult.Heat);
        cult.Heat = Math.Clamp(cult.Heat + (definition.Heat * (success || definition.Fight ? 1 : 2)), 0, 100);

        // Standing duties are reported together in the evening, and teach and stir nobody.
        if (mission.Standing)
        {
            Tally(mission, team, success);
            return;
        }

        string report = Resolve(mission, team, success);
        if (team.Count > 0)
        {
            Show(team[0], before);
        }

        // What is done to one person already names them.
        journal.Write(definition.ForPerson ? $"{definition.Name}: {report}" : $"{definition.Name} ({place}): {report}", success ? Tone.Good : Tone.Bad, definition.ForPerson ? mission.Target : -1, definition.ForPerson ? -1 : mission.Site);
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

    // What an order brought in, and the attention it drew, rises from whoever led it.
    private void Show(Person leader, (int Money, int Supplies, int Pamphlets, int Essence, double Heat) before)
    {
        CultState cult = session.State.Cult;
        (int Change, string Before, string After)[] gains = [(cult.Money - before.Money, "$", string.Empty), (cult.Supplies - before.Supplies, string.Empty, " supplies"), (cult.Pamphlets - before.Pamphlets, string.Empty, " pamphlets"), (cult.Essence - before.Essence, string.Empty, " essence")];
        foreach ((int change, string unit, string name) in gains.Where(gain => gain.Change > 0))
        {
            signals.Float(leader, $"+{unit}{change}{name}", Tone.Good);
        }

        int attention = (int)Math.Round(cult.Heat - before.Heat);
        if (attention != 0 && unlocks.Has(Feature.Heat))
        {
            signals.Float(leader, $"{attention:+0;-0} police attention", attention > 0 ? Tone.Bad : Tone.Good);
        }
    }

    private void Tally(Mission mission, List<Person> team, bool success)
    {
        CultState cult = session.State.Cult;
        (int money, int supplies, int pamphlets) = (cult.Money, cult.Supplies, cult.Pamphlets);
        hushed = true;
        Resolve(mission, team, success);
        hushed = false;
        DutyTake take = session.State.DutyTake;
        take.Errands++;
        take.Money += cult.Money - money;
        take.Supplies += cult.Supplies - supplies;
        take.Pamphlets += Math.Max(0, cult.Pamphlets - pamphlets);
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
            case MissionKind.Beg:
                {
                    cult.Tally(Counter.Begs);
                    int money = dice.Range(3, 7);
                    bool stranger = dice.Chance(0.1);
                    int given = (int)Math.Max(1, Math.Round((stranger ? money + 5 : money) * almanac.Generosity(mission.Site)));
                    return stranger ? Earn(given) + " A kind stranger!" : Earn(given);
                }

            case MissionKind.Dig:
                {
                    int found = dice.Range(2, 6);
                    string earned = Earn(found);
                    return unlocks.Has(Feature.Supplies) ? $"${found} and {Gather(dice.Range(1, 2))}" : earned;
                }

            case MissionKind.Talk:
                return Talk(state.People[mission.Target], definition.Strength * charm);
            case MissionKind.Chat:
                {
                    Person friend = state.People[mission.Target];
                    return Befriend(friend, definition.Strength * charm * needs.Boost(friend, mission.Kind), needs.Chatter(friend), Bubble.Question);
                }

            case MissionKind.GiftCoffee or MissionKind.GiftMeal or MissionKind.GiftPresent or MissionKind.GiftLavish:
                {
                    Person target = state.People[mission.Target];
                    target.NextGift = state.Minutes + 300;
                    cult.Tally(Counter.Gifts);
                    return Befriend(target, definition.Strength * charm * needs.Boost(target, mission.Kind), 100, Bubble.Heart);
                }

            case MissionKind.Ritual:
                {
                    Person target = state.People[mission.Guests[0]];
                    target.NextRitual = state.Minutes + 360;
                    signals.Show(target, Bubble.Eye);
                    int hold = recruiting.Wash(target, definition.Strength * (state.IsNight ? 1.25 : 1) * needs.Boost(target, mission.Kind));
                    // Joining is announced in its own words.
                    if (hold > 0 && !target.IsFollower)
                    {
                        signals.Float(target, $"+{hold} brainwashed", Tone.Omen);
                    }

                    return target.IsFollower ? $"{target.Name} opens their eyes and is yours." : hold == 0 ? $"{target.Name} would not sit through it." : $"The words take hold of {target.Name} ({(int)target.Brainwash}%).";
                }

            case MissionKind.Pamphlets:
                {
                    int reached = Preach(Audience(mission.Site, 4 + (3 * hands)), (success ? 10 : 4) * charm, Bubble.Pamphlet);
                    int tips = success ? dice.Range(1, 4) * hands : 0;
                    cult.Money += tips;
                    cult.Tally(Counter.PamphletRuns);
                    string took = reached == 0 ? "Nobody took a pamphlet" : $"{reached} took a pamphlet";
                    return tips > 0 ? $"{took}; ${tips} in tips." : $"{took}.";
                }

            case MissionKind.Print:
                cult.Pamphlets += 30;
                return "30 fresh pamphlets.";
            case MissionKind.Sermon:
                {
                    double pulpit = holdings.Controls(SiteKind.Church) ? 1.5 : 1;
                    int reached = Preach(Audience(mission.Site, 30), (success ? 12 : 4) * charm * pulpit, Bubble.Question);
                    int money = success ? dice.Range(1, 2) * reached : 0;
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

                    Preach(home, (success ? 17 : 5) * charm, Bubble.Question, 60);
                    return $"{home.Count} listened at the door.";
                }

            case MissionKind.Meeting:
                {
                    List<Person> guests = [.. mission.Guests.Select(id => state.People[id]).Where(person => person.At == mission.Site)];
                    Preach(guests, 15 * charm * (holdings.Controls(SiteKind.Church) ? 1.5 : 1), Bubble.Eye, 100);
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
                        recruiting.Wash(guest, 30 * needs.Boost(guest, MissionKind.Ritual));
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

            case MissionKind.OddJobs:
                return Earn(success ? dice.Range(22, 34) * hands : dice.Range(6, 10) * hands);
            case MissionKind.Collection:
                return Earn(state.Followers.Where(person => person.JailedUntil <= state.Minutes).Sum(_ => dice.Range(4, 9)) + dice.Range(3, 8));
            case MissionKind.BakeSale:
                {
                    Preach(Audience(mission.Site, 6), success ? 8 : 2, Bubble.Question);
                    int takings = success ? dice.Range(40, 70) + (team.Sum(person => person.Level(Skill.Charm)) * 6) : 12;
                    return Earn((int)(takings * almanac.Generosity(mission.Site)));
                }

            case MissionKind.Scavenge:
                return Gather(success ? dice.Range(6, 9) + (2 * (hands - 1)) : 2);
            case MissionKind.NightRecruiting:
                {
                    int reached = Preach(Audience(mission.Site, 3 + (2 * hands)), (success ? 18 : 5) * charm, Bubble.Eye, 60);
                    return reached == 0 ? "The place was empty." : reached == 1 ? "Somebody poured their heart out." : $"{reached} poured their hearts out.";
                }

            case MissionKind.Shoplift:
                if (!success)
                {
                    return "Caught with full pockets.";
                }

                cult.Tally(Counter.PettyCrimes);
                int taken = Loot(dice.Range(8, 25));
                Earn(taken);
                return $"${taken} and {Gather(dice.Range(4, 8))}";
            case MissionKind.Pickpocket:
                if (!success)
                {
                    return "A hand was slapped and a cry went up.";
                }

                cult.Tally(Counter.PettyCrimes);
                return Earn(Loot((int)(dice.Range(30, 75) * (1 + (0.4 * (hands - 1))))));
            case MissionKind.Burglary:
                {
                    if (!success)
                    {
                        return "The dog woke the street.";
                    }

                    List<Person> residents = [.. state.People.Where(person => person.Home == mission.Site)];
                    double wealth = residents.Count == 0 ? 2 : residents.Average(person => person.Wealth);
                    int money = Loot((int)(dice.Range(60, 110) * (0.6 + (wealth * 0.4))));
                    int supplies = dice.Range(2, 5);
                    cult.Money += money;
                    cult.Supplies += supplies;
                    cult.Tally(Counter.Burglaries);
                    signals.Play(Cue.Coin);
                    return $"${money} and {supplies} supplies.";
                }

            case MissionKind.Bail:
            case MissionKind.Jailbreak:
                if (!success)
                {
                    return "The bars hold.";
                }

                int freed = Release();
                return freed == 1 ? "1 walks free." : $"{freed} walk free.";
            case MissionKind.Racket:
                if (!success || site is null)
                {
                    return "The owner calls your bluff.";
                }

                cult.Protected.Add(site.Id);
                cult.Money += site.Type.Protection;
                return $"They will pay ${site.Type.Protection} a day.";
            case MissionKind.Smuggling:
                return success ? Earn((int)((dice.Range(450, 750) + (60 * hands)) * (holdings.Controls(SiteKind.Warehouse) ? 1.5 : 1))) : "The shipment is lost.";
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
                cult.Heat = Math.Min(cult.Heat, 35);
                cult.Money += 600;
                return "The precinct is yours for a night. The evidence burns.";
            case MissionKind.Blackmail:
                {
                    if (!success)
                    {
                        return "They threaten to call the state police.";
                    }

                    Person? official = state.People.FirstOrDefault(person => person.Role is Role.Councillor or Role.Mayor && !cult.Blackmailed.Contains(person.Id) && !person.IsFollower && !person.Gone);
                    if (official is null)
                    {
                        return "There is nobody left to squeeze.";
                    }

                    cult.Blackmailed.Add(official.Id);
                    cult.Money += dice.Range(100, 300);
                    return $"{official.Name} will do as you say.";
                }

            case MissionKind.RaiseBillboard:
                if (site is null)
                {
                    return "No board.";
                }

                cult.Billboards.Add(site.Id);
                Sway([.. state.People.Skip(1)], 2);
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
                    int reached = Preach(Audience(mission.Site, 60), 20 * charm, Bubble.Eye);
                    Sway([.. state.People.Skip(1)], 4);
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

    private List<Person> Audience(int site, int most)
        => [.. crowds.Near(site).Where(person => !person.IsFollower && !person.IsProphet).OrderByDescending(person => person.Susceptibility).Take(most)];

    private int Preach(List<Person> people, double amount, Bubble? bubble, double? limit = null)
    {
        List<Person> listeners = [.. people.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone)];
        foreach (Person person in listeners)
        {
            if (bubble is Bubble shown)
            {
                signals.Show(person, shown);
            }

            recruiting.Reveal(person);
            recruiting.Warm(person, amount, limit ?? recruiting.SmallTalk);
        }

        Sway(listeners, amount);
        return listeners.Count;
    }

    private void Sway(List<Person> people, double amount)
    {
        foreach (Person person in people.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone))
        {
            person.Opinion = Math.Min(100, person.Opinion + (amount * Math.Max(0.35, person.Susceptibility)));
        }
    }

    private string Talk(Person target, double amount)
    {
        GameState state = session.State;
        recruiting.Reveal(target);
        state.Cult.Tally(Counter.Talks);
        // The first whisper lets the prophet read a whole knot of people at once.
        if (state.Cult.DarkLevel >= 1)
        {
            foreach (Person other in state.People.Where(other => !other.IsProphet && crowds.Visible(other) && other.Position.DistanceTo(target.Position) <= 6))
            {
                recruiting.Reveal(other);
            }
        }

        Befriend(target, amount, recruiting.SmallTalk, Bubble.Question);
        string result = recruiting.Reluctance(target) ?? $"Trust {(int)target.Confidence}%.";
        string openness = target.Susceptibility >= 1.2 ? "lost and looking" : target.Susceptibility >= 1 ? "open to it" : target.Susceptibility >= 0.7 ? "wary" : "closed off";
        string lack = needs.Read(target) is Lack read ? $" {read.Story}" : string.Empty;
        return $"{target.Name} seems {openness}.{lack} {result}";
    }

    private string Befriend(Person target, double amount, double limit, Bubble bubble)
    {
        target.NextChat = session.State.Minutes + 180;
        signals.Show(target, bubble);
        int gained = recruiting.Warm(target, amount, limit);
        if (gained > 0)
        {
            signals.Float(target, $"+{gained} trust", Tone.Good);
        }

        return gained > 0 ? $"{target.Name} trusts you a little more ({(int)target.Confidence}%)." : recruiting.Reluctance(target) is string reluctance ? $"{target.Name} holds back. {reluctance}" : $"{target.Name} gives nothing more away.";
    }

    private int Loot(int money)
        => (int)(money * (holdings.Controls(SiteKind.PawnShop) ? 1.5 : 1));

    private string Earn(int money)
    {
        session.State.Cult.Money += money;
        if (!hushed)
        {
            signals.Play(Cue.Coin);
        }

        return $"${money}.";
    }

    private string Gather(int supplies)
    {
        session.State.Cult.Supplies += supplies;
        return supplies == 1 ? "1 supply." : $"{supplies} supplies.";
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
