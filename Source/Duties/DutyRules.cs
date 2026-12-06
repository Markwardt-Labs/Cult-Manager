namespace Markwardt.CultManager;

/// <summary>
/// What duties yield, use up and ask for as things stand.
/// </summary>
internal interface IDutyRules
{
    /// <summary>
    /// Gets how many pamphlets there must be before printing stops.
    /// </summary>
    int PamphletLimit { get; }

    /// <summary>
    /// Gets the places a duty can be shown being done at now.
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
    /// Gets how many of the catalog's hours of work are done in an hour awake. The catalog's figures are a day's work
    /// over 24 hours, and all of it is done while up.
    /// </summary>
    double Pace { get; }

    /// <summary>
    /// Tells whether somebody is in bed, and so getting nothing done.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <returns>Whether they are.</returns>
    bool Asleep(Person worker);

    /// <summary>
    /// Gets what a way of winning trust costs for an hour of work now.
    /// </summary>
    /// <param name="approach">Which.</param>
    /// <returns>The dollars.</returns>
    double Price(Approach approach);

    /// <summary>
    /// Gets what an hour of work at somebody's duty uses up.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="approach">The way of winning trust, where it is that.</param>
    /// <returns>The amounts.</returns>
    IReadOnlyDictionary<Goods, double> Uses(DutyKind kind, Approach approach = Approach.Talk);

    /// <summary>
    /// Gets what an hour of work at a duty brings in, which only who does it and what the cult owns can change.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="worker">Who does it, or null for anybody.</param>
    /// <returns>The amounts.</returns>
    IReadOnlyDictionary<Goods, double> Yields(DutyKind kind, Person? worker = null);

    /// <summary>
    /// Gets the strangers an investigation could still find out about.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="site">Where they live or work, or -1 for anywhere.</param>
    /// <returns>Them, none where the duty is not an investigation.</returns>
    IReadOnlyList<Person> Unfound(DutyKind kind, int site = -1);

    /// <summary>
    /// Tells why an investigation would be funds for nothing: nobody is left for it to find, and it brings in nothing else.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="site">Where, or -1 for anywhere.</param>
    /// <returns>The reason, or null.</returns>
    string? Barren(DutyKind kind, int site = -1);

    /// <summary>
    /// Gets how many minutes of work it takes somebody to find a stranger out.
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
    /// Gets the chance that an hour of work at crime ends in handcuffs.
    /// </summary>
    /// <param name="worker">Who.</param>
    /// <returns>The chance, 0 for lawful work.</returns>
    double Risk(Person worker);

    /// <summary>
    /// Gets words for what an hour awake at a duty brings and costs.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="worker">Who does it, or null for anybody.</param>
    /// <returns>The words.</returns>
    string Rate(DutyKind kind, Person? worker = null);

    /// <summary>
    /// Gets the same as figures: what is brought, what is used, who is found out about and the attention drawn.
    /// </summary>
    /// <param name="kind">The duty.</param>
    /// <param name="worker">Who would do it, or null for anybody.</param>
    /// <returns>The figures, none where nothing can be counted.</returns>
    IReadOnlyList<RateFigure> Figures(DutyKind kind, Person? worker = null);
}

/// <inheritdoc />
internal sealed class DutyRules(IGameSession session, IDutyCatalog catalog, IHoldings holdings, IUnlocks unlocks, IDailyRound daily, ITimetable timetable, IPoliceWork police) : IDutyRules
{
    private readonly double arrests = 0.04;

    /// <inheritdoc />
    public int PamphletLimit { get; } = 60;

    /// <inheritdoc />
    public double Pace => 24 / timetable.Waking;

    /// <inheritdoc />
    public bool Asleep(Person worker)
        => timetable.Asleep(worker, session.State.Minutes);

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
        => kind == DutyKind.Befriend && Price(approach) > 0 ? new Dictionary<Goods, double> { [Goods.Funds] = Price(approach) } : catalog.Get(kind).Uses;

    /// <inheritdoc />
    public IReadOnlyDictionary<Goods, double> Yields(DutyKind kind, Person? worker = null)
    {
        DutyDefinition duty = catalog.Get(kind);
        double share = Prowess(worker, duty.Skill);
        double funds = duty.Crime && holdings.Controls(SiteKind.PawnShop) ? share * 1.5 : share;
        funds *= kind == DutyKind.OddJobs && holdings.Controls(SiteKind.Factory) ? 1.25 : 1;
        return duty.Yields
            .Where(yield => yield.Key != Goods.Supplies || unlocks.Has(Feature.Supplies))
            .ToDictionary(yield => yield.Key, yield => yield.Value * (yield.Key == Goods.Funds ? funds : share));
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
        double help = 1 + (holdings.Controls(SiteKind.Bar) ? 0.25 : 0) + (holdings.Controls(SiteKind.Library) ? 0.25 : 0) + (holdings.Controls(SiteKind.PostOffice) ? 0.35 : 0) + (session.State.Cult.Works.Contains(PublicWork.ReadingRoom) ? 0.17 : 0);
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
        if (kind == DutyKind.Print && cult.Pamphlets >= PamphletLimit)
        {
            return $"There are {Icon.Pamphlets.Glyph} enough.";
        }

        if (!catalog.Get(kind).ForPerson && Places(kind).Count == 0)
        {
            return "There is nowhere to do it.";
        }

        if (Barren(kind) is string barren)
        {
            return barren;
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
            Goods.Funds when cult.Funds < 1 => $"There are no {Icon.Funds.Glyph} for it.",
            // Something that runs by itself must never spend what the cult would miss.
            Goods.Funds when cult.Funds - 1 < daily.Upkeep => $"The {Icon.Funds.Glyph} are being kept for the rent.",
            Goods.Supplies when cult.Supplies < 1 => $"There are no {Icon.Supplies.Glyph} left.",
            Goods.Supplies when cult.Supplies - 1 < Shortfall() => $"The {Icon.Supplies.Glyph} are being kept for supper.",
            Goods.Pamphlets when cult.Pamphlets < 1 => $"There are no {Icon.Pamphlets.Glyph} left.",
            Goods.Essence when cult.Essence < 1 => $"There is no {Icon.Essence.Glyph} left.",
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
    public double Risk(Person worker)
    {
        if (worker.Doing is not DutyKind kind || !catalog.Get(kind).Crime)
        {
            return 0;
        }

        DutyDefinition duty = catalog.Get(kind);
        CultState cult = session.State.Cult;
        int percent = 60 + ((worker.Level(duty.Skill) - duty.Difficulty) * 10);
        percent -= cult.Heat >= police.Watchful ? 10 : 0;
        percent += cult.Patron == Patron.ManyEyed ? 8 : 0;
        return (100 - Math.Clamp(percent, 5, 97)) / 100.0 * arrests;
    }

    /// <inheritdoc />
    public string Rate(DutyKind kind, Person? worker = null)
    {
        IReadOnlyList<RateFigure> figures = Figures(kind, worker);
        return string.Join(' ', new[]
        {
            Told("Finds", figures.Where(figure => figure.Icon == Icon.Find)),
            Told("Brings", figures.Where(figure => figure.Icon is not (Icon.Find or Icon.Heat) && figure.Amount > 0)),
            Told("Uses", figures.Where(figure => figure.Amount < 0).Select(figure => figure with { Amount = -figure.Amount })),
            Reaching(kind, worker),
            Told("Draws", figures.Where(figure => figure.Icon == Icon.Heat)),
            "Nothing is done asleep.",
        }.Where(words => words.Length > 0));
    }

    /// <inheritdoc />
    public IReadOnlyList<RateFigure> Figures(DutyKind kind, Person? worker = null)
    {
        DutyDefinition duty = catalog.Get(kind);
        List<RateFigure> figures = [.. Yields(kind, worker).Select(yield => new RateFigure { Icon = yield.Key.Icon, Amount = yield.Value * Pace })];
        figures.AddRange(Uses(kind, worker?.Doing == kind ? worker.Approach : Approach.Talk).Select(use => new RateFigure { Icon = use.Key.Icon, Amount = -use.Value * Pace }));
        if (duty.Uncovers is not null)
        {
            figures.Add(new() { Icon = Icon.Find, Amount = 60 * Pace / Search(kind, worker) });
        }

        if (unlocks.Has(Feature.Heat) && duty.Heat > 0)
        {
            figures.Add(new() { Icon = Icon.Heat, Amount = duty.Heat * session.State.Wariness.Notice * Pace });
        }

        return figures;
    }

    private string Told(string verb, IEnumerable<RateFigure> figures)
        => string.Join(", ", figures.Select(figure => figure.Text)) is { Length: > 0 } told ? $"{verb} {told}." : string.Empty;

    // A follower's paper and baking get the cult noticed, but win nobody's trust.
    private string Reaching(DutyKind kind, Person? worker)
    {
        DutyDefinition duty = catalog.Get(kind);
        return duty.Hearers == 0 ? string.Empty
            : worker is not null && !Trusted(worker) ? "Gets the cult noticed in town."
            : $"Warms up to {duty.Hearers} you have found, and gets the cult noticed.";
    }
}
