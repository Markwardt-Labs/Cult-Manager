namespace Markwardt.CultManager;

/// <summary>
/// What the cult can do beyond the valley: look into its enemies in the city, claim and fight for its districts,
/// storm the rivals' home towns, answer their raids on the valley, strike at the order, and claim small places.
/// </summary>
internal interface IConquest
{
    /// <summary>
    /// Gets how many districts of the city are the cult's.
    /// </summary>
    int Held { get; }

    /// <summary>
    /// Gets what a deed of the war costs and asks.
    /// </summary>
    /// <param name="act">The deed.</param>
    /// <returns>Its price.</returns>
    ConquestPrice Price(ConquestAct act);

    /// <summary>
    /// Tells whether the cult knows who holds a district.
    /// </summary>
    /// <param name="district">The district.</param>
    /// <returns>Whether it does.</returns>
    bool Known(int district);

    /// <summary>
    /// Names whoever holds a district, as far as the cult knows.
    /// </summary>
    /// <param name="district">The district.</param>
    /// <returns>The words.</returns>
    string Holder(int district);

    /// <summary>
    /// Tells why nothing more can be found out about the cult's enemies now.
    /// </summary>
    /// <returns>The reason, or null.</returns>
    string? ScoutRefusal();

    /// <summary>
    /// Looks into the cult's enemies: the next rival, where a known rival comes from, or the order.
    /// </summary>
    void Scout();

    /// <summary>
    /// Tells why a district cannot be claimed now.
    /// </summary>
    /// <param name="district">The district.</param>
    /// <returns>The reason, or null.</returns>
    string? ClaimRefusal(int district);

    /// <summary>
    /// Stakes a claim on a district.
    /// </summary>
    /// <param name="district">The district.</param>
    void Claim(int district);

    /// <summary>
    /// Tells why a rival's district cannot be fought for now.
    /// </summary>
    /// <param name="district">The district.</param>
    /// <returns>The reason, or null.</returns>
    string? RaidRefusal(int district);

    /// <summary>
    /// Takes the faithful against a rival in its district.
    /// </summary>
    /// <param name="district">The district.</param>
    void Raid(int district);

    /// <summary>
    /// Tells why a rival's home town cannot be stormed now.
    /// </summary>
    /// <param name="rival">The rival.</param>
    /// <returns>The reason, or null.</returns>
    string? AssaultRefusal(int rival);

    /// <summary>
    /// Takes the faithful against a rival's home town.
    /// </summary>
    /// <param name="rival">The rival.</param>
    void Assault(int rival);

    /// <summary>
    /// Tells why the order's cathedral cannot be stormed now.
    /// </summary>
    /// <returns>The reason, or null.</returns>
    string? PurgeRefusal();

    /// <summary>
    /// Takes the faithful against the order in its cathedral.
    /// </summary>
    void Purge();

    /// <summary>
    /// Tells why a small place cannot be claimed now.
    /// </summary>
    /// <param name="destination">The place.</param>
    /// <returns>The reason, or null.</returns>
    string? OutpostRefusal(Destination destination);

    /// <summary>
    /// Goes to a small place and claims it for what it yields.
    /// </summary>
    /// <param name="destination">The place.</param>
    void Outpost(Destination destination);

    /// <summary>
    /// Brings in what the cult holds and decides what its enemies do, as a new day begins.
    /// </summary>
    void Midnight();

    /// <summary>
    /// Brings a raid on the valley to a head once it is due.
    /// </summary>
    /// <param name="hour">The hour that has begun.</param>
    void Hour(int hour);
}

/// <inheritdoc />
internal sealed class Conquest : IConquest
{
    private readonly IGameSession session;
    private readonly IAtlas atlas;
    private readonly IFlock flock;
    private readonly IBattlefield battlefield;
    private readonly IReputation reputation;
    private readonly INewsFeed news;
    private readonly ISignals signals;
    private readonly IDice dice;
    private readonly ISanctumCatalog sanctums;
    private readonly IReputationCatalog levels;
    private readonly int squadSize = 12;
    private readonly int warning = 3;
    private readonly int calm = 5;

    /// <summary>
    /// Initializes a new instance of the <see cref="Conquest"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="atlas">The world map.</param>
    /// <param name="flock">The faithful.</param>
    /// <param name="battlefield">Where fights are fought.</param>
    /// <param name="reputation">Where deeds are counted.</param>
    /// <param name="news">News.</param>
    /// <param name="signals">Sounds and floating words.</param>
    /// <param name="dice">Chance.</param>
    /// <param name="sanctums">The cult's homes.</param>
    /// <param name="levels">The climb.</param>
    public Conquest(IGameSession session, IAtlas atlas, IFlock flock, IBattlefield battlefield, IReputation reputation, INewsFeed news, ISignals signals, IDice dice, ISanctumCatalog sanctums, IReputationCatalog levels)
    {
        this.session = session;
        this.atlas = atlas;
        this.flock = flock;
        this.battlefield = battlefield;
        this.reputation = reputation;
        this.news = news;
        this.signals = signals;
        this.dice = dice;
        this.sanctums = sanctums;
        this.levels = levels;
        battlefield.Ended += Fought;
    }

    /// <inheritdoc />
    public int Held => session.State.Conquest.Districts.Count(district => district.Owner == Hold.Cult);

    private ConquestState War => session.State.Conquest;

    private bool InCity => session.State.Locale == Locale.City;

    private int Standing => levels.Standing(session.State.Level);

    /// <inheritdoc />
    public ConquestPrice Price(ConquestAct act)
        => act switch
        {
            ConquestAct.Scout => new(8000 + (2000 * Standing), 0, 0, 1, 1),
            ConquestAct.Claim => new(20000 + (10000 * Held), 0, 0, 2, squadSize),
            ConquestAct.Raid => new(0, 20, 0, 4, squadSize),
            ConquestAct.Assault => new(60000, 40, 0, 6, squadSize),
            _ => new(0, 60, 20, 8, squadSize + 2),
        };

    /// <inheritdoc />
    public bool Known(int district)
        => District(district).Owner switch
        {
            Hold.Ashen => War.Rivals[0].Known,
            Hold.Tide => War.Rivals[1].Known,
            Hold.Gilded => War.Rivals[2].Known,
            Hold.Order => War.OrderKnown,
            _ => true,
        };

    /// <inheritdoc />
    public string Holder(int district)
        => !Known(district) ? "Somebody else"
            : District(district).Owner switch
            {
                Hold.Free => "Nobody",
                Hold.Cult => "You",
                Hold.Order => "The secret order",
                Hold owner => atlas.Rivals.First(rival => rival.Hold == owner).Name,
            };

    /// <inheritdoc />
    public string? ScoutRefusal()
    {
        GameState state = session.State;
        if (!InCity)
        {
            return "There is nobody to ask here.";
        }

        if (!War.HasLeads(Standing))
        {
            return Standing < 3 ? "Nobody has noticed you yet, and you have not noticed them." : "Nothing more can be found out yet.";
        }

        if (War.LastScoutDay == state.Day)
        {
            return "Somebody has already been out looking today.";
        }

        return Refusal(ConquestAct.Scout);
    }

    /// <inheritdoc />
    public void Scout()
    {
        if (ScoutRefusal() is not null)
        {
            return;
        }

        GameState state = session.State;
        ConquestPrice price = Price(ConquestAct.Scout);
        Person scout = Squad(1)[0] is int id ? state.People[id] : state.Prophet;
        state.Cult.Funds -= price.Funds;
        War.LastScoutDay = state.Day;
        if (!dice.Chance(Math.Min(0.95, 0.5 + (0.1 * scout.Level(Skill.Stealth)))))
        {
            news.Post($"{(scout.IsProphet ? "You" : scout.Name)} spent the day in the wrong streets and learned nothing.", Tone.Bad);
            signals.Play(Cue.Failure);
            return;
        }

        string learned;
        if (Standing >= 3 && War.Rivals.FindIndex(rival => !rival.Known) is int first and >= 0)
        {
            War.Rivals[first].Known = true;
            learned = $"{atlas.Rivals[first].Name} are in the city. {atlas.Rivals[first].Blurb}";
        }
        else if (Standing >= 5 && War.Rivals.FindIndex(rival => rival.Known && !rival.HomeKnown && !rival.Destroyed) is int home and >= 0)
        {
            War.Rivals[home].HomeKnown = true;
            Waypoint town = atlas.HomeOf(home);
            learned = $"{atlas.Rivals[home].Name} come from {town.Name}, {town.Hours} hours away. It is on the world map now.";
        }
        else
        {
            War.OrderKnown = true;
            learned = "Every leader you have followed answers to one hidden order, whose knights hold the old cathedral and the city's heart.";
        }

        news.Post(learned, Tone.Omen);
        signals.Play(Cue.Success);
        reputation.Earn(Deed.Scout, scout);
    }

    /// <inheritdoc />
    public string? ClaimRefusal(int district)
    {
        if (!InCity)
        {
            return "Only the city has districts.";
        }

        DistrictState state = District(district);
        switch (state.Owner)
        {
            case Hold.Cult:
                return "Already yours.";
            case Hold.Free:
                break;
            case Hold.Order:
                if (district == 4 ? session.State.OfficialsHeld < 3 : !War.OrderBroken)
                {
                    return district == 4 ? $"Needs three of the city's leaders on your side: {session.State.OfficialsHeld} so far." : "The order's knights hold it while the cathedral stands.";
                }

                break;
            default:
                if (!Known(district))
                {
                    return "Find out who holds it first.";
                }

                if (!state.Broken)
                {
                    return "Its holders still have it guarded: beat them in a fight first.";
                }

                break;
        }

        return Refusal(ConquestAct.Claim);
    }

    /// <inheritdoc />
    public void Claim(int district)
    {
        if (ClaimRefusal(district) is not null)
        {
            return;
        }

        GameState state = session.State;
        state.Cult.Funds -= Price(ConquestAct.Claim).Funds;
        DistrictState taken = District(district);
        taken.Owner = Hold.Cult;
        taken.Broken = false;
        news.Post($"{session.Town.Quarters[district].Name} is yours: the streets answer to {state.Identity.Name} now.", Tone.Good);
        signals.Play(Cue.Success);
        reputation.Earn(Deed.Claim, state.Prophet);
    }

    /// <inheritdoc />
    public string? RaidRefusal(int district)
    {
        if (!InCity)
        {
            return "Only the city has districts.";
        }

        DistrictState state = District(district);
        if (state.Owner is not (Hold.Ashen or Hold.Tide or Hold.Gilded))
        {
            return state.Owner == Hold.Order ? "The order is not yet a rival you can fight." : "Nobody there to fight.";
        }

        if (!Known(district))
        {
            return "Find out who holds it first.";
        }

        return state.Broken ? "Its guard is already broken." : Refusal(ConquestAct.Raid);
    }

    /// <inheritdoc />
    public void Raid(int district)
    {
        if (RaidRefusal(district) is not null)
        {
            return;
        }

        int rival = RivalOf(District(district).Owner);
        int strength = War.Rivals[rival].Strength;
        Fight(ConquestAct.Raid, session.Town.Quarters[district].Seat, Math.Clamp(3 + (strength / 12), 3, 10), strength / 35, SkirmishCause.Turf, district);
    }

    /// <inheritdoc />
    public string? AssaultRefusal(int rival)
    {
        if (!InCity)
        {
            return "The road to the rival's town starts in the city.";
        }

        RivalState state = War.Rivals[rival];
        return state.Destroyed ? "They are already finished."
            : !state.HomeKnown ? "You do not know where they come from."
            : Standing < 6 ? "Not yet: the city does not know you well enough to follow you out of it."
            : Refusal(ConquestAct.Assault);
    }

    /// <inheritdoc />
    public void Assault(int rival)
    {
        if (AssaultRefusal(rival) is not null)
        {
            return;
        }

        int strength = War.Rivals[rival].Strength;
        Fight(ConquestAct.Assault, session.Town.First(SiteKind.Park).Id, 5 + (strength / 15), 2 + (strength / 35), SkirmishCause.Assault, rival);
    }

    /// <inheritdoc />
    public string? PurgeRefusal()
    {
        if (!InCity)
        {
            return "The cathedral is in the city.";
        }

        if (!War.OrderKnown)
        {
            return "You do not know who holds the city yet.";
        }

        if (War.OrderBroken)
        {
            return "The order is broken.";
        }

        return Standing < 10 ? "Not yet: the order is stronger than anything you have faced." : Refusal(ConquestAct.Purge);
    }

    /// <inheritdoc />
    public void Purge()
    {
        if (PurgeRefusal() is not null)
        {
            return;
        }

        Fight(ConquestAct.Purge, session.Town.Quarters[1].Seat, 8, 4, SkirmishCause.Purge, -1);
    }

    /// <inheritdoc />
    public string? OutpostRefusal(Destination destination)
    {
        GameState state = session.State;
        Waypoint place = atlas.Get(destination);
        if (place.Kind != WaypointKind.Outpost)
        {
            return "Not a place that can be claimed.";
        }

        if (state.Level < place.Reveal)
        {
            return "Nobody has told you of it yet.";
        }

        if (War.Claimed.Contains(destination))
        {
            return "Already yours.";
        }

        if (battlefield.Current is not null)
        {
            return "A fight is raging.";
        }

        if (state.Prophet.Away)
        {
            return "You are not here: go there first.";
        }

        if (!flock.Free(state.Prophet))
        {
            return "You are busy.";
        }

        if (state.Cult.Funds < place.Funds)
        {
            return $"Needs {place.Funds.AsFunds}.";
        }

        return state.Cult.Supplies < place.Supplies ? $"Needs {place.Supplies}{Icon.Supplies.Glyph}." : null;
    }

    /// <inheritdoc />
    public void Outpost(Destination destination)
    {
        if (OutpostRefusal(destination) is not null)
        {
            return;
        }

        GameState state = session.State;
        Waypoint place = atlas.Get(destination);
        state.Cult.Funds -= place.Funds;
        state.Cult.Supplies -= place.Supplies;
        War.Claimed.Add(destination);
        state.Minutes += place.Hours * 2 * 60;
        news.Post($"{place.Name} is yours after a day on the road. It sends in {place.Yield} each day.", Tone.Good);
        signals.Play(Cue.Success);
    }

    /// <inheritdoc />
    public void Midnight()
    {
        GameState state = session.State;
        CultState cult = state.Cult;
        if (War.Claimed.Contains(Destination.HollowFarm))
        {
            cult.Supplies += 6;
        }

        if (War.Claimed.Contains(Destination.BlackwaterLake))
        {
            cult.Essence += 4;
        }

        if (War.Claimed.Contains(Destination.RidgeLookout))
        {
            cult.Heat = Math.Max(0, cult.Heat - 15);
        }

        if (War.Claimed.Contains(Destination.CrossroadsMarket))
        {
            cult.Pamphlets += 12;
        }

        if (War.Claimed.Contains(Destination.OldQuarry))
        {
            cult.Funds += 9000 + (1000 * Standing);
        }

        if (InCity && Held > 0)
        {
            int income = Held * (3000 + (1000 * Standing));
            cult.Funds += income;
        }

        Threaten();
    }

    /// <inheritdoc />
    public void Hour(int hour)
    {
        GameState state = session.State;
        if (War.Threat is not Threat threat || battlefield.Current is not null || state.Day < threat.Day || (state.Day == threat.Day && hour < 18))
        {
            return;
        }

        string rival = atlas.Rivals[threat.Rival].Name;
        GameState? valley = state.Locale == Locale.Valley ? state : state.Elsewhere.FirstOrDefault(other => other.Locale == Locale.Valley);
        if (valley is null)
        {
            War.Threat = null;
            return;
        }

        if (state.Locale == Locale.Valley && !state.Prophet.Away)
        {
            List<int> defenders = Squad(squadSize);
            int sanctum = session.Town.Base(state.Cult.SanctumLevel).Id;
            if (defenders.Count == 0)
            {
                news.Post($"{rival} come to Pine Valley, and nobody is free to stand against them.", Tone.Bad);
                Overrun(valley, threat.Rival);
                return;
            }

            news.Post($"{rival} are raiding your home! {defenders.Count} stand ready.", Tone.Bad, site: sanctum);
            Muster(defenders, sanctum);
            int strength = War.Rivals[threat.Rival].Strength;
            battlefield.Start(0, sanctum, defenders, Math.Max(2, 4 + (strength / 15) - (state.Cult.Upgrades.Contains(Upgrade.Watchtower) ? 2 : 0)), strength / 40, SkirmishCause.Defence, threat.Rival);
            return;
        }

        // Far away, those left behind hold it or they do not.
        double held = valley.Followers.Where(person => !person.Away).Sum(person => 1 + person.Level(Skill.Muscle)) * (valley.Cult.Upgrades.Contains(Upgrade.Watchtower) ? 1.5 : 1);
        double attack = 8 + (War.Rivals[threat.Rival].Strength / 4.0);
        if (held * (0.6 + (dice.Roll() * 0.8)) >= attack)
        {
            Beaten(threat);
            news.Post($"{rival} raided Pine Valley, and the faithful you left there turned them back.", Tone.Good);
            reputation.Earn(Deed.Defence, state.Prophet);
        }
        else
        {
            news.Post($"{rival} raided Pine Valley, and the few you left there could not stop them.", Tone.Bad);
            Overrun(valley, threat.Rival);
        }
    }

    private DistrictState District(int index)
        => War.Districts[index];

    private int RivalOf(Hold hold)
        => atlas.Rivals.ToList().FindIndex(rival => rival.Hold == hold);

    // The reasons that apply to every deed of the war: who is free, and what it takes.
    private string? Refusal(ConquestAct act)
    {
        GameState state = session.State;
        ConquestPrice price = Price(act);
        if (battlefield.Current is not null)
        {
            return "A fight is already raging.";
        }

        if (state.Prophet.Away)
        {
            return "You are not here: go there first.";
        }

        if (state.Cult.Funds < price.Funds)
        {
            return $"Needs {price.Funds.AsFunds}.";
        }

        if (state.Cult.Supplies < price.Supplies)
        {
            return $"Needs {price.Supplies}{Icon.Supplies.Glyph}.";
        }

        if (state.Cult.Essence < price.Essence)
        {
            return $"Needs {price.Essence}{Icon.Essence.Glyph}.";
        }

        int free = Squad(squadSize).Count;
        return free < price.Team ? (price.Team == 1 ? "Nobody is free." : $"Needs {price.Team} free people: {free} are.") : null;
    }

    // The prophet, who can cast spells, and then the strongest of whoever is free.
    private List<int> Squad(int most)
    {
        GameState state = session.State;
        IEnumerable<Person> fighters = state.Followers.Where(person => flock.Free(person) && !person.Away).OrderByDescending(person => person.Level(Skill.Muscle) + person.Level(Skill.Stealth));
        IEnumerable<Person> team = flock.Free(state.Prophet) ? fighters.Prepend(state.Prophet) : fighters;
        return [.. team.Take(most).Select(person => person.Id)];
    }

    private void Muster(List<int> team, int site)
    {
        GameState state = session.State;
        foreach (int id in team)
        {
            Person person = state.People[id];
            person.Position = session.Town.Sites[site].Entrance.Center;
            person.Path.Clear();
            person.Goal = -1;
            person.At = -1;
            person.Entourage = false;
        }
    }

    private void Fight(ConquestAct act, int site, int officers, int riot, SkirmishCause cause, int subject)
    {
        GameState state = session.State;
        ConquestPrice price = Price(act);
        List<int> team = Squad(price.Max);
        state.Cult.Funds -= price.Funds;
        state.Cult.Supplies -= price.Supplies;
        state.Cult.Essence -= price.Essence;
        Muster(team, site);
        battlefield.Start(0, site, team, officers, riot, cause, subject);
    }

    private void Fought(Skirmish skirmish, bool won)
    {
        if (skirmish.Cause == SkirmishCause.Police)
        {
            return;
        }

        GameState state = session.State;
        switch (skirmish.Cause)
        {
            case SkirmishCause.Turf when won:
                {
                    DistrictState district = District(skirmish.Subject);
                    RivalState rival = War.Rivals[RivalOf(district.Owner)];
                    district.Broken = true;
                    rival.Strength = Math.Max(15, rival.Strength - 12);
                    state.Cult.Funds += 15000 + (5000 * Standing);
                    news.Post($"{session.Town.Quarters[skirmish.Subject].Name} is broken: the guard is gone and the district can be claimed.", Tone.Good);
                    reputation.Earn(Deed.Turf, state.Prophet);
                    break;
                }

            case SkirmishCause.Assault when won:
                Destroy(skirmish.Subject);
                state.Cult.Funds += 40000 + (10000 * Standing);
                reputation.Earn(Deed.Assault, state.Prophet);
                break;
            case SkirmishCause.Purge when won:
                War.OrderBroken = true;
                War.OrderStrength = 0;
                foreach ((DistrictState district, int index) in War.Districts.Select((district, index) => (district, index)).Where(entry => entry.district.Owner == Hold.Order))
                {
                    district.Owner = Hold.Free;
                }

                news.Post("The cathedral bells stop. The order's knights are scattered, and the city has nobody left to answer to but you.", Tone.Omen);
                reputation.Earn(Deed.Purge, state.Prophet);
                break;
            case SkirmishCause.Defence when won && War.Threat is Threat threat:
                Beaten(threat);
                reputation.Earn(Deed.Defence, state.Prophet);
                break;
            case SkirmishCause.Defence when War.Threat is Threat lost:
                Overrun(state, lost.Rival);
                break;
            default:
                break;
        }
    }

    private void Destroy(int rival)
    {
        RivalState state = War.Rivals[rival];
        state.Destroyed = true;
        state.Strength = 0;
        Hold hold = atlas.Rivals[rival].Hold;
        foreach (DistrictState district in War.Districts.Where(district => district.Owner == hold))
        {
            district.Owner = Hold.Free;
            district.Broken = false;
        }

        if (War.Threat?.Rival == rival)
        {
            War.Threat = null;
        }

        news.Post($"{atlas.Rivals[rival].Name} are finished: their hall at {atlas.HomeOf(rival).Name} burns, and the streets they held in the city have no master.", Tone.Omen);
    }

    private void Beaten(Threat threat)
    {
        War.Threat = null;
        War.LastThreatDay = session.State.Day;
        War.Defended++;
        War.Rivals[threat.Rival].Strength = Math.Max(15, War.Rivals[threat.Rival].Strength - 8);
        news.Post($"Pine Valley holds. {atlas.Rivals[threat.Rival].Name} go home with their dead.", Tone.Good);
    }

    // The raiders have their way: some of the cult's funds go, and the faithful at home lose heart.
    private void Overrun(GameState valley, int rival)
    {
        CultState cult = session.State.Cult;
        int taken = (int)(cult.Funds * 0.2);
        cult.Funds -= taken;
        foreach (Person person in valley.Followers.Where(person => !person.Away))
        {
            person.Loyalty = Math.Max(0, person.Loyalty - 12);
        }

        War.Threat = null;
        War.LastThreatDay = session.State.Day;
        War.Overrun++;
        news.Post($"{atlas.Rivals[rival].Name} sack the valley and carry off {taken.AsFunds}. The faithful there are shaken.", Tone.Bad);
        signals.Alarm();
    }

    private void Threaten()
    {
        GameState state = session.State;
        if (War.Threat is Threat coming)
        {
            if (coming.Day - state.Day == 1)
            {
                news.Post($"{atlas.Rivals[coming.Rival].Name} will strike Pine Valley tomorrow evening.", Tone.Bad);
            }

            return;
        }

        List<int> alive = [.. War.Rivals.Select((rival, index) => (rival, index)).Where(entry => !entry.rival.Destroyed && entry.rival.Known).Select(entry => entry.index)];
        if (Standing < 6 || alive.Count == 0 || state.Day - War.LastThreatDay < calm || !dice.Chance(0.5))
        {
            return;
        }

        int rivalIndex = alive[dice.Range(0, alive.Count - 1)];
        War.Threat = new Threat { Rival = rivalIndex, Day = state.Day + warning };
        news.Post($"{atlas.Rivals[rivalIndex].Name} are marching on Pine Valley and will be there on day {War.Threat.Day}. Go home, or those you left there stand alone.", Tone.Bad);
        signals.Alarm();
    }
}

/// <summary>
/// The deeds of the war in the city.
/// </summary>
internal enum ConquestAct
{
    /// <summary>Looking into the cult's enemies.</summary>
    Scout,

    /// <summary>Claiming a district.</summary>
    Claim,

    /// <summary>A fight in a rival's district.</summary>
    Raid,

    /// <summary>A fight on the road to a rival's town.</summary>
    Assault,

    /// <summary>A fight in the order's cathedral.</summary>
    Purge,
}

/// <summary>
/// What a deed of the war takes.
/// </summary>
/// <param name="Funds">Funds.</param>
/// <param name="Supplies">Supplies.</param>
/// <param name="Essence">Essence.</param>
/// <param name="Team">The fewest who must be free to go.</param>
/// <param name="Max">The most who go.</param>
internal readonly record struct ConquestPrice(int Funds, int Supplies, int Essence, int Team, int Max)
{
    /// <summary>
    /// Spells out what it costs.
    /// </summary>
    /// <returns>The words, or an empty string if it is free.</returns>
    public string Words()
    {
        List<string> parts = [];
        if (Funds > 0)
        {
            parts.Add(Funds.AsFunds);
        }

        if (Supplies > 0)
        {
            parts.Add($"{Supplies}{Icon.Supplies.Glyph}");
        }

        if (Essence > 0)
        {
            parts.Add($"{Essence}{Icon.Essence.Glyph}");
        }

        return parts.Count == 0 ? string.Empty : string.Join(", ", parts);
    }
}
