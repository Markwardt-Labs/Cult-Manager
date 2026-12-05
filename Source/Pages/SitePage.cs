namespace Markwardt.CultManager;

/// <summary>
/// The page about one place.
/// </summary>
internal interface ISitePage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SitePage(IGameSession session, IAttention attention, IMissionCatalog catalog, IMissionBoard board, ICrowds crowds, IHeadquarters headquarters, IHoldings holdings, IUnlocks unlocks, ILivery livery, IDutyCatalog dutyCatalog, IDuties duties, IDutyRules rules) : ISitePage
{
    private readonly int occupants = 24;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Site;

    /// <inheritdoc />
    public string Signature()
    {
        if (attention.Site < 0)
        {
            return "none";
        }

        CultState cult = session.State.Cult;
        string actions = string.Join(',', Here().Select(mission => Refusal(mission) ?? "ok"));
        return $"{attention.Site}|{cult.ReputationLevel}|{cult.SanctumLevel}|{string.Join(',', crowds.Inside(attention.Site).Select(person => $"{person.Id}{person.Known}{person.IsFollower}"))}|{cult.Protected.Contains(attention.Site)}|{session.State.Controlled.Contains(attention.Site)}|{actions}|{string.Join(',', DutiesHere().Select(kind => $"{kind}{(duties.Best(kind) is Person best ? $"{best.Id}{duties.Words(best)}" : string.Empty)}{string.Join('.', Posted(kind).Select(person => person.Id))}"))}";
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
        into.Heading(headquarters.NameOf(site));
        into.Text(site.Kind == SiteKind.Headquarters && session.State.Cult.SanctumLevel < 3 ? "A weed-choked lot with a house nobody wants. Yet." : site.Type.Blurb, "Faint");
        if (home)
        {
            into.Text("You live here.", "Faint");
        }

        if (!site.Type.Outdoor && site.Type.Residents == 0 && site.Type.CloseHour - site.Type.OpenHour != 24)
        {
            into.Text($"Open {site.Type.OpenHour:00}:00 to {site.Type.CloseHour:00}:00", "Faint");
        }

        if (unlocks.Has(Feature.Town))
        {
            Hold(into, site);
        }

        List<MissionDefinition> missions = [.. Here()];
        if (missions.Count > 0)
        {
            into.Heading("Do here");
            foreach (MissionDefinition mission in missions)
            {
                int cost = board.Cost(mission.Kind);
                string text = cost > 0 ? $"{mission.Name} ({cost.Dollars})" : mission.Name;
                into.Action(text, () => Begin(mission, site), Refusal(mission), mission.Description);
            }
        }

        Work(into, site);
        if (home && unlocks.Has(Feature.Home))
        {
            into.Action("Open the home panel", () => attention.Toggle(PageKind.Sanctum));
        }

        List<Person> inside = [.. crowds.Inside(site.Id).Where(person => !person.Gone)];
        into.Heading($"{(site.Type.Outdoor ? "Stopped here" : "Inside now")}: {inside.Count}");
        if (site.Type.Outdoor)
        {
            into.Text("Those only passing through are not counted.", "Faint");
        }
        foreach (Person person in inside.Take(occupants))
        {
            HBoxContainer row = into.Row();
            row.AddChild(UiExtensions.Picture(livery.Likeness(person.Face), new Vector2(18, 30)));
            string mark = person.IsFollower ? "  (faithful)" : person.Known && !person.IsProphet ? "  (met)" : string.Empty;
            Button button = row.Action($"{person.Name}{mark}", () => attention.PickPerson(person.Id), tooltip: person.Title);
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ClipText = true;
        }

        if (inside.Count > occupants)
        {
            into.Text($"And {inside.Count - occupants} more.", "Faint");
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
        card.Text(yours ? earns ? $"Yours. Earns ${site.Type.Income} a day." : "Yours."
            : session.State.Cult.Protected.Contains(site.Id) ? $"Pays you ${site.Type.Protection} a day."
            : earns ? $"Independent. Would earn you ${site.Type.Income} a day." : "Independent.");
        if (holdings.Gift(site.Kind) is string gift)
        {
            card.Text(gift, "Faint");
        }

        card.Action($"Run by {head.Name}", () =>
        {
            attention.PickPerson(head.Id);
            attention.Watch(head.Id);
        }, tooltip: "Convert whoever runs a place and it is yours.");
    }

    private void Work(VBoxContainer into, Site site)
    {
        List<DutyKind> here = [.. DutiesHere()];
        if (here.Count == 0)
        {
            return;
        }

        into.Heading("Duties here");
        foreach (DutyKind kind in here)
        {
            DutyDefinition duty = dutyCatalog.Get(kind);
            Person? worker = duties.Best(kind);
            // Said as the order it is, or a name would read as somebody already at it.
            string who = worker is null ? string.Empty : worker.IsProphet ? ": go yourself" : $": send {worker.Name.Split(' ')[0]}";
            string leaving = worker is not null && duties.Words(worker) is string busy ? $" {(worker.IsProphet ? "You leave" : "They leave")} off: {busy.TrimEnd('.')}." : string.Empty;
            into.Action($"{duty.Name}{who}", () =>
            {
                if (duties.Best(kind) is Person chosen)
                {
                    duties.Assign(chosen, kind, post: site.Id);
                }
            }, rules.Barren(kind, site.Id) ?? (worker is null ? duties.Refusal(session.State.Prophet, kind) ?? "Nobody can take this." : null), $"Keeps at it here until told otherwise. {rules.Rate(kind)}{leaving}");
            foreach (Person person in Posted(kind))
            {
                into.Action($"Stop {(person.IsProphet ? "yourself" : person.Name)}", () => duties.Stop(person), tooltip: person.Stopping).ClipText = true;
            }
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
            && (mission.Targets.Contains(session.Town.Sites[attention.Site].Kind) || (mission.AtHome && attention.Site == headquarters.Base.Id)));
}
