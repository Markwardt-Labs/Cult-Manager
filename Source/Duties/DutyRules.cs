namespace Markwardt.CultManager;

/// <summary>
/// What duties yield, use up and ask for as things stand.
/// </summary>
internal interface IDutyRules
{
    /// <summary>
    /// Gets the places a duty can be done at now.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <returns>The places.</returns>
    IReadOnlyList<Site> Places(DutyKind kind);

    /// <summary>
    /// Tells whether somebody is able to lead what only the prophet or an Acolyte can.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>Whether they are.</returns>
    bool Trusted(Person person);

    /// <summary>
    /// Tells why somebody may not do what only the prophet or an Acolyte can, or why too few stand behind it.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="kind">The duty.</param>
    /// <returns>The reason, or null.</returns>
    string? Unfit(Person person, DutyKind kind);

    /// <summary>
    /// Gets how much more somebody's talent brings in, 1 being ordinary.
    /// </summary>
    /// <param name="worker">Who, or null for anybody.</param>
    /// <param name="skill">The talent.</param>
    /// <returns>The share.</returns>
    double Prowess(Person? worker, Skill skill);

    /// <summary>
    /// Gets what a way of winning trust costs in an hour now.
    /// </summary>
    /// <param name="approach">Which.</param>
    /// <returns>The dollars.</returns>
    double Price(Approach approach);

    /// <summary>
    /// Gets what an hour of somebody's duty uses up.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="approach">The way of winning trust, where it is that.</param>
    /// <returns>The amounts.</returns>
    IReadOnlyDictionary<Goods, double> Uses(DutyKind kind, Approach approach = Approach.Talk);

    /// <summary>
    /// Gets what an hour of a duty brings in.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="worker">Who does it, or null for anybody.</param>
    /// <param name="site">Where, or -1 for anywhere.</param>
    /// <returns>The amounts.</returns>
    IReadOnlyDictionary<Goods, double> Yields(DutyKind kind, Person? worker = null, int site = -1);

    /// <summary>
    /// Gets the strangers an investigation could still find out about.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="site">Where they live or work, or -1 for anywhere.</param>
    /// <returns>Them, none where the duty is not an investigation.</returns>
    IReadOnlyList<Person> Unfound(DutyKind kind, int site = -1);

    /// <summary>
    /// Tells why an investigation would be money for nothing: nobody is left for it to find, and it brings in nothing else.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="site">Where, or -1 for anywhere.</param>
    /// <returns>The reason, or null.</returns>
    string? Barren(DutyKind kind, int site = -1);

    /// <summary>
    /// Gets how many minutes it takes somebody to find a stranger out.
    /// </summary>
    /// <param name="kind">The investigation.</param>
    /// <param name="worker">Who does it, or null for anybody.</param>
    /// <returns>The minutes.</returns>
    double Search(DutyKind kind, Person? worker = null);

    /// <summary>
    /// Tells why somebody cannot get on with their duty, wherever they are.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <returns>The reason, or null if nothing is in the way.</returns>
    string? Obstacle(Person worker);

    /// <summary>
    /// Tells what could not be paid for if a duty were taken up now.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="approach">The way of winning trust, where that is the duty.</param>
    /// <returns>The reason, or null if there is the means.</returns>
    string? Short(DutyKind kind, Approach approach = Approach.Talk);

    /// <summary>
    /// Gets the chance that an hour of crime ends in handcuffs.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <param name="site">Where.</param>
    /// <returns>The chance, 0 for lawful work.</returns>
    double Risk(Person worker, int site);

    /// <summary>
    /// Gets words for what an hour of a duty brings and costs.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="worker">Who does it, or null for anybody.</param>
    /// <returns>The words.</returns>
    string Rate(DutyKind kind, Person? worker = null);
}

/// <inheritdoc />
internal sealed class DutyRules(IGameSession session, IDutyCatalog catalog, IHoldings holdings, IAlmanac almanac, ICrowds crowds, IWeather weather, IUnlocks unlocks, IDailyRound daily) : IDutyRules
{
    private readonly int enoughPamphlets = 60;
    private readonly double arrests = 0.04;
    // How many with time on their hands make for an ordinary hour, and how far a crowd can better it.
    private readonly double usual = 20;
    private readonly double thronged = 1.8;
    private readonly double nocturne = 1.5;

    /// <inheritdoc />
    public IReadOnlyList<Site> Places(DutyKind kind)
    {
        DutyDefinition duty = catalog.Get(kind);
        CultState cult = session.State.Cult;
        int home = session.Town.Base(cult.SanctumLevel).Id;
        bool atHome = duty.AtHome && cult.Upgrades.Contains(Upgrade.PrintingPress);
        return [.. session.Town.Sites.Where(site => duty.Places.Contains(site.Kind) || (atHome && site.Id == home))];
    }

    /// <inheritdoc />
    public bool Trusted(Person person)
        => person.IsProphet || person.Rank >= Rank.Acolyte;

    /// <inheritdoc />
    public string? Unfit(Person person, DutyKind kind)
    {
        DutyDefinition duty = catalog.Get(kind);
        if (duty.Leader == Leader.Trusted && !Trusted(person))
        {
            // Acolytes are not spoken of before anybody can be raised to one.
            return unlocks.Has(Feature.Ranks) ? "Only you or an Acolyte can win people over." : "Only you can win people over, until followers can be raised.";
        }

        GameState state = session.State;
        // An Acolyte cannot stand behind themselves.
        return duty.Followers > 0 && state.Followers.Count(follower => follower != person && follower.JailedUntil <= state.Minutes) < duty.Followers ? $"Needs {duty.Followers} followers behind it." : null;
    }

    /// <inheritdoc />
    public double Prowess(Person? worker, Skill skill)
        => worker is null ? 1 : Math.Clamp(1 + ((worker.Level(skill) - 2) * 0.15), 0.7, 2);

    /// <inheritdoc />
    public double Price(Approach approach)
        => approach is Approach.Coffee or Approach.Meal && holdings.Controls(SiteKind.Diner) ? 0 : catalog.Get(approach).Price;

    /// <inheritdoc />
    public IReadOnlyDictionary<Goods, double> Uses(DutyKind kind, Approach approach = Approach.Talk)
        => kind == DutyKind.Befriend && Price(approach) > 0 ? new Dictionary<Goods, double> { [Goods.Money] = Price(approach) } : catalog.Get(kind).Uses;

    /// <inheritdoc />
    public IReadOnlyDictionary<Goods, double> Yields(DutyKind kind, Person? worker = null, int site = -1)
    {
        DutyDefinition duty = catalog.Get(kind);
        double share = Prowess(worker, duty.Skill);
        if (kind == DutyKind.Reagents && session.State.IsNight)
        {
            share *= nocturne;
        }

        double money = share;
        if (site >= 0)
        {
            if (kind is DutyKind.Beg or DutyKind.BakeSale)
            {
                money *= almanac.Generosity(site);
            }

            // In quarters, so that what is forecast does not shift with every soul that comes and goes.
            if (duty.Passers)
            {
                money *= Math.Min(thronged, Math.Ceiling(crowds.Passing(site).Count() / usual * 4) / 4);
            }
        }

        if (duty.Crime && holdings.Controls(SiteKind.PawnShop))
        {
            money *= 1.5;
        }

        return duty.Yields
            .Where(yield => yield.Key != Goods.Supplies || unlocks.Has(Feature.Supplies))
            .ToDictionary(yield => yield.Key, yield => yield.Value * (yield.Key == Goods.Money ? money : share));
    }

    /// <inheritdoc />
    public IReadOnlyList<Person> Unfound(DutyKind kind, int site = -1)
        => catalog.Get(kind).Uncovers is int highest
            ? [.. session.State.People.Where(person => !person.Known && !person.IsFollower && !person.IsProphet && !person.Gone && person.Tier <= highest && (site < 0 || person.Home == site || person.Work == site))]
            : [];

    /// <inheritdoc />
    public string? Barren(DutyKind kind, int site = -1)
    {
        DutyDefinition duty = catalog.Get(kind);
        return duty.Uncovers is not null && duty.Yields.Count == 0 && Unfound(kind, site).Count == 0
            ? $"Nobody {(site < 0 ? string.Empty : "here ")}is left to find out about that way."
            : null;
    }

    /// <inheritdoc />
    public double Search(DutyKind kind, Person? worker = null)
    {
        DutyDefinition duty = catalog.Get(kind);
        double help = 1 + (holdings.Controls(SiteKind.Bar) ? 0.25 : 0) + (holdings.Controls(SiteKind.Library) ? 0.25 : 0) + (holdings.Controls(SiteKind.PostOffice) ? 0.35 : 0);
        return duty.Search / (Prowess(worker, duty.Skill) * help);
    }

    /// <inheritdoc />
    public string? Obstacle(Person worker)
    {
        if (worker.Doing is not DutyKind kind)
        {
            return null;
        }

        if (Unfit(worker, kind) is string unfit)
        {
            return unfit;
        }

        CultState cult = session.State.Cult;
        if (kind == DutyKind.Print && cult.Pamphlets >= enoughPamphlets)
        {
            return "There are pamphlets enough.";
        }

        if (!catalog.Get(kind).ForPerson && Places(kind).Count == 0)
        {
            return "There is nowhere to do it.";
        }

        if (Barren(kind) is string barren)
        {
            return barren;
        }

        if (catalog.Get(kind).WhenOpen && !Places(kind).Any(site => site.Type.OpenAt(session.State.Clock / 60)))
        {
            return "Everywhere is shut at this hour.";
        }

        return Uses(kind, worker.Approach).Keys.Where(good => worker.Labor.Prepaid.GetValueOrDefault(good) < 0.001).Select(Lack).FirstOrDefault(lack => lack is not null);
    }

    /// <inheritdoc />
    public string? Short(DutyKind kind, Approach approach = Approach.Talk)
        => Uses(kind, approach).Keys.Select(Lack).FirstOrDefault(lack => lack is not null);

    private string? Lack(Goods good)
    {
        CultState cult = session.State.Cult;
        return good switch
        {
            Goods.Money when cult.Money < 1 => "There is no money for it.",
            // Something that runs by itself must never spend what the cult would miss.
            Goods.Money when cult.Money - 1 < daily.Upkeep => "The money is being kept for the rent.",
            Goods.Supplies when cult.Supplies < 1 => "There are no supplies left.",
            Goods.Supplies when cult.Supplies - 1 < Shortfall() => "The supplies are being kept for supper.",
            Goods.Pamphlets when cult.Pamphlets < 1 => "There are no pamphlets left.",
            Goods.Essence when cult.Essence < 1 => "There is no essence left.",
            _ => null,
        };
    }

    // What tonight's meal takes from the stores, over what arrives before it.
    private int Shortfall()
    {
        Accounts accounts = daily.Forecast();
        return accounts.SuppliesUsed - accounts.SuppliesGained;
    }

    /// <inheritdoc />
    public double Risk(Person worker, int site)
    {
        if (worker.Doing is not DutyKind kind || !catalog.Get(kind).Crime)
        {
            return 0;
        }

        DutyDefinition duty = catalog.Get(kind);
        GameState state = session.State;
        int percent = 55 + ((worker.Level(duty.Skill) - duty.Difficulty) * 10);
        percent += state.IsNight ? 12 : 0;
        percent += weather.Now switch
        {
            Sky.Fog => 12,
            Sky.Rain => 8,
            _ => 0,
        };
        percent -= Math.Min(30, crowds.Near(site).Count(person => person.Role == Role.Officer && !person.IsFollower) * 15);
        percent -= state.Cult.Heat >= 50 ? 10 : 0;
        percent += state.Cult.Patron == Patron.ManyEyed ? 8 : 0;
        return (100 - Math.Clamp(percent, 5, 97)) / 100.0 * arrests;
    }

    /// <inheritdoc />
    public string Rate(DutyKind kind, Person? worker = null)
    {
        List<string> parts = [.. Yields(kind, worker).Select(yield => Amount(yield.Key, yield.Value))];
        List<string> costs = [.. Uses(kind, worker?.Doing == kind ? worker.Approach : Approach.Talk).Select(use => Amount(use.Key, use.Value))];
        string crowd = catalog.Get(kind).Passers ? ", more when many are about and less when few are" : string.Empty;
        string brings = parts.Count > 0 ? $"About {string.Join(", ", parts)} an hour{crowd}." : string.Empty;
        string uses = costs.Count > 0 ? $"Uses {string.Join(", ", costs)} an hour." : string.Empty;
        string notice = unlocks.Has(Feature.Heat) && catalog.Get(kind).Heat > 0 ? "Draws police attention." : string.Empty;
        string finds = catalog.Get(kind).Uncovers is not null ? $"Finds somebody out about every {Math.Round(Search(kind, worker) / 5) * 5:0} minutes." : string.Empty;
        return string.Join(' ', new[] { finds, brings, uses, notice }.Where(words => words.Length > 0));
    }

    private string Amount(Goods good, double amount)
    {
        // Money is told to the cent, goods to the tenth.
        string number = amount.ToString(good == Goods.Money && amount % 1 != 0 ? "0.00" : "0.#", CultureInfo.InvariantCulture);
        return good == Goods.Money ? $"${number}" : $"{number} {good.ToString().ToLowerInvariant()}";
    }
}
