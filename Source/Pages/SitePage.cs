namespace Markwardt.CultManager;

/// <summary>
/// The page about one place.
/// </summary>
internal interface ISitePage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SitePage(IGameSession session, IAttention attention, IMissionCatalog catalog, IMissionBoard board, ICrowds crowds, IHeadquarters headquarters, IHoldings holdings, IUnlocks unlocks, ILivery livery, IWardrobe wardrobe, IDutyCatalog dutyCatalog, IDuties duties, IDutyRules rules) : ISitePage
{
    private readonly int occupants = 24;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Site;

    /// <inheritdoc />
    public string Title => attention.Site < 0 ? string.Empty : headquarters.NameOf(session.Town.Sites[attention.Site]);

    /// <inheritdoc />
    public string About => attention.Site < 0 ? string.Empty
        : session.Town.Sites[attention.Site].Kind == SiteKind.Headquarters && session.State.Cult.SanctumLevel < 3 ? "A weed-choked lot with a house nobody wants. Yet."
        : session.Town.Sites[attention.Site].Type.Blurb;

    /// <inheritdoc />
    public string Signature()
    {
        if (attention.Site < 0)
        {
            return "none";
        }

        CultState cult = session.State.Cult;
        string actions = string.Join(',', Here().Select(mission => Refusal(mission) ?? "ok"));
        return $"{attention.Site}|{!session.Town.Sites[attention.Site].Type.OpenAt(session.State.Clock / 60)}|{cult.ReputationLevel}|{cult.SanctumLevel}|{string.Join(',', Roster(session.Town.Sites[attention.Site]).Select(entry => $"{entry.Group}{entry.Person.Id}{entry.Person.Known}{entry.Person.IsFollower}{entry.Here}"))}|{cult.Protected.Contains(attention.Site)}|{session.State.Controlled.Contains(attention.Site)}|{actions}|{string.Join(',', DutiesHere().Select(kind => $"{kind}{(duties.Best(kind) is Person best ? $"{best.Id}{duties.Words(best)}" : string.Empty)}{string.Join('.', Posted(kind).Select(person => person.Id))}"))}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        if (attention.Site < 0)
        {
            return;
        }

        Site site = session.Town.Sites[attention.Site];
        bool home = site.Id == headquarters.Base.Id;
        if (!site.Type.Outdoor && site.Type.Residents == 0 && site.Type.CloseHour - site.Type.OpenHour != 24)
        {
            bool closed = !site.Type.OpenAt(session.State.Clock / 60);
            into.Note($"Open {site.Type.OpenHour:00}:00 to {site.Type.CloseHour:00}:00{(closed ? ", closed now" : string.Empty)}", closed ? Palette.Bad : Palette.Bone);
        }

        if (home)
        {
            HBoxContainer lived = into.Row();
            lived.Line("You live here.", "Value");
            if (unlocks.Has(Feature.Home))
            {
                lived.Small("Home panel", () => attention.Toggle(PageKind.Sanctum));
            }
        }

        if (unlocks.Has(Feature.Town))
        {
            Hold(into, site);
        }

        List<MissionDefinition> missions = [.. Here()];
        if (missions.Count > 0)
        {
            into.Section("Do here");
            GridContainer offered = into.Grid(2);
            foreach (MissionDefinition mission in missions)
            {
                int cost = board.Cost(mission.Kind);
                string text = cost > 0 ? $"{mission.Name} ({cost.AsFunds})" : mission.Name;
                Button button = offered.Small(text, () => Begin(mission, site), Refusal(mission), mission.Description);
                button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                button.ClipText = true;
            }
        }

        Work(into, site);

        List<(string Group, Person Person, bool Here)> roster = [.. Roster(site)];
        into.Section($"Here now: {roster.Where(entry => entry.Here).Select(entry => entry.Person.Id).Distinct().Count()}").Explain(site.Type.Outdoor ? "Those only passing through are not counted." : "Everyone inside, whether they work or live here or not.");
        People(into, "Workers", roster, "Work", "Those who work here. A filled dot is somebody here now.");
        People(into, "Residents", roster, "Home", "Those who live here. A filled dot is somebody here now.");
        People(into, "Visitors", roster, "Visit", "Here now, but neither working nor living here.");
    }

    private void People(VBoxContainer into, string title, List<(string Group, Person Person, bool Here)> roster, string group, string explanation)
    {
        List<(string Group, Person Person, bool Here)> members = [.. roster.Where(entry => entry.Group == group).OrderByDescending(entry => entry.Here)];
        if (members.Count == 0)
        {
            return;
        }

        string count = group == "Visit" ? $"{members.Count}" : $"{members.Count(entry => entry.Here)} of {members.Count} here";
        into.Section($"{title}: {count}").Explain(explanation);
        GridContainer people = into.Grid(2);
        foreach ((string _, Person person, bool here) in members.Take(occupants))
        {
            HBoxContainer row = people.Row(2);
            row.AddChild(UiExtensions.Picture(livery.Likeness(wardrobe.Portrait(person)), new Vector2(14, 24)));
            Label dot = row.Text(here ? "\u25cf" : "\u25cb");
            dot.AddThemeColorOverride("font_color", here ? Palette.Good : Palette.Faint);
            dot.Explain(here ? "Here now." : "Not here.");
            bool met = person.Known && !person.IsProphet;
            string mark = person.IsFollower ? ", one of the faithful" : met ? ", somebody you have met" : string.Empty;
            Button button = row.Link(person.Name, () => attention.PickPerson(person.Id), $"{person.Title}{mark}");
            if (person.IsFollower || met)
            {
                button.AddThemeColorOverride("font_color", person.IsFollower ? Palette.Omen : Palette.Good);
            }
        }

        if (members.Count > occupants)
        {
            into.Note($"And {members.Count - occupants} more.");
        }
    }

    private IEnumerable<(string Group, Person Person, bool Here)> Roster(Site site)
    {
        HashSet<int> inside = [.. crowds.Inside(site.Id).Where(person => !person.Gone).Select(person => person.Id)];
        bool housed = !headquarters.Base.Type.Outdoor;
        foreach (Person person in session.State.People.Where(person => !person.Gone))
        {
            bool lives = person.IsFollower && housed ? site.Id == headquarters.Base.Id : person.Home == site.Id;
            bool works = person.Work == site.Id;
            bool here = inside.Contains(person.Id);
            if (works)
            {
                yield return ("Work", person, here);
            }

            if (lives)
            {
                yield return ("Home", person, here);
            }

            if (here && !works && !lives)
            {
                yield return ("Visit", person, true);
            }
        }
    }

    private void Hold(VBoxContainer into, Site site)
    {
        if (holdings.Head(site.Id) is not Person head)
        {
            return;
        }

        VBoxContainer card = into.Card();
        bool yours = session.State.Controlled.Contains(site.Id);
        bool earns = site.Type.Income > 0;
        Label standing = card.Text(yours ? earns ? $"Yours, {site.Type.Income.AsFunds} a day" : "Yours"
            : session.State.Cult.Protected.Contains(site.Id) ? $"Pays you {site.Type.Protection.AsFunds} a day"
            : earns ? $"Independent, {site.Type.Income.AsFunds} a day" : "Independent", "Value");
        if (holdings.Gift(site.Kind) is string gift)
        {
            standing.Explain(gift);
        }

        card.Link($"Run by {head.Name}  \u00bb", () =>
        {
            attention.PickPerson(head.Id);
            attention.Watch(head.Id);
        }, "Convert whoever runs a place and it is yours.");
    }

    private void Work(VBoxContainer into, Site site)
    {
        List<DutyKind> here = [.. DutiesHere()];
        if (here.Count == 0)
        {
            return;
        }

        into.Section("Duties here").Explain("Keeps at it here until told otherwise. Each button names whoever would be sent.");
        GridContainer offered = into.Grid(2);
        List<Person> posted = [];
        foreach (DutyKind kind in here)
        {
            DutyDefinition duty = dutyCatalog.Get(kind);
            Person? worker = duties.Best(kind);
            // Said as the order it is, or a name would read as somebody already at it.
            string who = worker is null ? "nobody can" : worker.IsProphet ? "go yourself" : $"send {worker.Name.Split(' ')[0]}";
            string leaving = worker is not null && duties.Words(worker) is string busy ? $" {(worker.IsProphet ? "You leave" : "They leave")} off: {busy.TrimEnd('.')}." : string.Empty;
            Button button = offered.Small($"{duty.Name}\n{who}", () =>
            {
                if (duties.Best(kind) is Person chosen)
                {
                    duties.Assign(chosen, kind, post: site.Id);
                }
            }, rules.Barren(kind, site.Id) ?? (worker is null ? duties.Refusal(session.State.Prophet, kind) ?? "Nobody can take this." : null), $"Keeps at it here until told otherwise. {rules.Rate(kind)}{leaving}");
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ClipText = true;
            posted.AddRange(Posted(kind));
        }

        foreach (Person person in posted)
        {
            into.Small($"Stop {(person.IsProphet ? "yourself" : person.Name)}: {duties.Words(person)}", () => duties.Stop(person), tooltip: person.Stopping).ClipText = true;
        }
    }

    private IEnumerable<DutyKind> DutiesHere()
        => duties.Offered.Where(kind => rules.Places(kind).Any(site => site.Id == attention.Site));

    private IEnumerable<Person> Posted(DutyKind kind)
        => duties.Doing(kind).Where(person => person.Post == attention.Site);

    private void Begin(MissionDefinition mission, Site site)
    {
        if (mission.Direct)
        {
            board.Order(mission.Kind, site.Id);
        }
        else
        {
            attention.Prepare(mission.Kind, site.Id, board.Suggest(mission.Kind));
        }
    }

    private string? Refusal(MissionDefinition mission)
        => mission.Direct ? board.OrderRefusal(mission.Kind, attention.Site) : board.Refusal(mission.Kind) ?? board.TargetRefusal(mission.Kind, attention.Site);

    private IEnumerable<MissionDefinition> Here()
        => catalog.All.Where(mission => !mission.Hidden && mission.ReputationLevel <= session.State.Cult.ReputationLevel
            && mission.Fits(session.Town.Sites[attention.Site], headquarters.Base));
}
