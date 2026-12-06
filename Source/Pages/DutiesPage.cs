namespace Markwardt.CultManager;

/// <summary>
/// The page of duties: what everybody is kept at, and what it all comes to.
/// </summary>
internal interface IDutiesPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class DutiesPage(IGameSession session, IAttention attention, IDutyCatalog catalog, IDuties duties, IDutyRules rules, IDailyRound daily, IUnlocks unlocks) : IDutiesPage
{
    private readonly int named = 6;
    private readonly List<Action> live = [];
    private readonly HashSet<DutyKind> listed = [];

    /// <inheritdoc />
    public PageKind Kind => PageKind.Duties;

    /// <inheritdoc />
    public string Title => "Duties";

    /// <inheritdoc />
    public string Aside => session.State.Followers.Any() ? $"{duties.Idle} of {session.State.Followers.Count()} idle" : "No followers";

    /// <inheritdoc />
    public string About => "Whoever has a duty keeps at it until you say otherwise, going to bed for eight hours a day, when nothing comes of it.";

    /// <inheritdoc />
    public string Signature()
    {
        // Only what adds, removes or reorders anything: what merely reads differently is updated in place.
        Person prophet = session.State.Prophet;
        string general = string.Join(';', duties.Offered.Select(kind =>
        {
            IReadOnlyList<Person> workers = duties.Doing(kind);
            return $"{kind}{Open(kind, workers)}{prophet.Doing == kind}{Rallying(kind)}{listed.Contains(kind)}{string.Join(',', workers.Select(person => person.Id))}";
        }));
        string winning = string.Join(';', Winning().Select(person => $"{person.Id}.{person.Subject}{person.Doing}"));
        string ready = string.Join(',', duties.Ready.Take(named).Select(person => $"{person.Id}{duties.Best(DutyKind.Rite, person.Id) is null}"));
        return $"{general}|{winning}|{ready}|{duties.Idle}|{session.State.Followers.Count()}|{Busy()}|{unlocks.Has(Feature.Ranks)}|{unlocks.Has(Feature.Prospects)}";
    }

    /// <inheritdoc />
    public void Update()
    {
        foreach (Action change in live)
        {
            change();
        }
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        live.Clear();
        HBoxContainer summary = into.Row();
        HFlowContainer totals = summary.Flow();
        Keep(() => totals.Rates(Totals(), Together));
        if (Busy())
        {
            summary.Twice("Stop all followers", duties.StopAll);
        }

        foreach (DutyKind kind in duties.Offered)
        {
            General(into.Card(), kind);
        }

        People(into);
    }

    private void General(VBoxContainer card, DutyKind kind)
    {
        DutyDefinition duty = catalog.Get(kind);
        IReadOnlyList<Person> workers = duties.Doing(kind);
        int followers = workers.Count(person => !person.IsProphet);
        Person prophet = session.State.Prophet;
        bool open = Open(kind, workers);

        HBoxContainer title = card.Row();
        title.Line(duty.Name).Explain($"{duty.Description} Whoever does it is better for {duty.Skill.ToString().ToLowerInvariant()}.");
        if (prophet.Doing == kind)
        {
            title.Small("Stop", () => duties.Stop(prophet), tooltip: prophet.Stopping).ThemeTypeVariation = "SmallChosen";
        }
        else
        {
            Button mine = title.Small("Do it", () => duties.Assign(prophet, kind));
            Keep(() => Gate(mine, duties.Refusal(prophet, kind), "Do it yourself."));
        }

        if (open)
        {
            Button fewer = title.Small("-", () => duties.Remove(kind), followers == 0 ? "No follower is doing this." : null, "Take one follower off it.");
            fewer.CustomMinimumSize = new Vector2(22, 0);
            Label count = title.Tag($"{followers}", "Value");
            count.CustomMinimumSize = new Vector2(18, 0);
            count.HorizontalAlignment = HorizontalAlignment.Center;
            Button more = title.Small("+", () => duties.Add(kind));
            more.CustomMinimumSize = new Vector2(22, 0);
            Keep(() => Gate(more, Refusal(kind), "Give it to an idle follower."));
            // Always there, so that the steppers of every duty stand in one column.
            title.Small("All", () => duties.AssignRest(kind), Rallying(kind) ? null : duties.Idle > 1 ? "Only sent one at a time." : "Fewer than two followers are idle.", $"Send all idle followers ({duties.Idle}).");
        }
        else
        {
            Label only = title.Tag("  You only", "Faint");
            only.Explain(unlocks.Has(Feature.Ranks) ? "Only you or an Acolyte can do this." : "Only you can do this, until followers can be raised.");
        }

        HBoxContainer about = card.Row();
        HFlowContainer rate = about.Flow();
        Keep(() =>
        {
            // Preaching of a kind uses and brings nothing that could be counted, and would otherwise say nothing.
            string told = rules.Rate(kind);
            rate.Rates(rules.Figures(kind), _ => told, duty.Hearers > 0 ? "gets the cult noticed" : string.Empty, told);
        });
        if (workers.Count > 0)
        {
            bool shown = listed.Contains(kind);
            Button who = about.Small(shown ? "Hide" : $"Who ({workers.Count})", () => Toggle(kind), tooltip: shown ? "Put the list away." : "List everyone doing it.");
            who.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        }

        if (listed.Contains(kind))
        {
            Workers(card, workers, duty.Skill);
        }
        else
        {
            Label held = card.Note(string.Empty, Palette.Gold);
            Keep(() => Say(held, workers.Count(person => duties.Waiting(person) is not null) is int count and > 0 ? $"{count} held up." : string.Empty));
        }
    }

    private void Workers(VBoxContainer card, IReadOnlyList<Person> workers, Skill skill)
    {
        foreach (Person person in workers)
        {
            int id = person.Id;
            Button button = card.Link(string.Empty, () => Show(id));
            Person worker = person;
            Keep(() =>
            {
                string waiting = (duties.Waiting(worker) ?? duties.Resting(worker)) is string reason ? $": {reason}" : string.Empty;
                button.Text = $"{(worker.IsProphet ? "You" : worker.Name)}, {skill.ToString().ToLowerInvariant()} {worker.Level(skill)}{waiting}  \u00bb";
                button.TooltipText = button.Text.Wrapped;
            });
        }
    }

    private void Toggle(DutyKind kind)
    {
        if (!listed.Remove(kind))
        {
            listed.Add(kind);
        }
    }

    // What no follower may do yet has nothing to count them with.
    private bool Open(DutyKind kind, IReadOnlyList<Person> workers)
        => catalog.Get(kind).Leader != Leader.Trusted || workers.Any(person => !person.IsProphet) || session.State.Followers.Any(rules.Trusted);

    // Whether every idle follower can be sent to it at once.
    private bool Rallying(DutyKind kind)
        => duties.Idle > 1 && catalog.Get(kind).Leader != Leader.Trusted && Refusal(kind) is null;

    private bool Busy()
        => session.State.Followers.Any(person => person.Doing is not null);

    private void Keep(Action change)
    {
        change();
        live.Add(change);
    }

    // A line with nothing to say takes no room.
    private void Say(Label label, string words)
    {
        label.Text = words;
        label.Visible = words.Length > 0;
    }

    private void Gate(Button button, string? refusal, string tooltip = "")
    {
        button.Disabled = refusal is not null;
        button.TooltipText = (refusal ?? tooltip).Wrapped;
    }

    // Why no idle follower can be given it.
    private string? Refusal(DutyKind kind)
    {
        List<Person> idle = [.. session.State.Followers.Where(person => person.Doing is null)];
        return !session.State.Followers.Any() ? "You have no followers yet."
            : idle.Count == 0 ? "No follower is idle."
            : idle.Any(person => duties.Refusal(person, kind) is null) ? null
            : duties.Refusal(idle[0], kind);
    }

    private void People(VBoxContainer into)
    {
        if (!unlocks.Has(Feature.Prospects))
        {
            return;
        }

        into.Section("Winning people");
        List<Person> winning = [.. Winning()];
        if (winning.Count == 0)
        {
            into.Note("Nobody yet.").Explain("Start from the Prospects panel or by clicking somebody in town.");
        }

        foreach (Person person in winning)
        {
            VBoxContainer card = into.Card();
            Person worker = person;
            HBoxContainer row = card.Row();
            Label doing = row.Text(string.Empty);
            int subject = person.Subject;
            row.Small("Find", () => Show(subject), tooltip: "Find who is being won over.");
            row.Small("Stop", () => duties.Stop(person), tooltip: person.Stopping);
            (ProgressBar bar, Label words) = card.Meter(0, string.Empty);
            Label waiting = card.Note(string.Empty, Palette.Gold);
            Keep(() =>
            {
                doing.Text = $"{(worker.IsProphet ? "You" : worker.Name)}: {duties.Words(worker)}";
                Say(waiting, duties.Waiting(worker) ?? duties.Resting(worker) ?? string.Empty);
                bar.Value = Progress(worker);
                words.Text = $"{(worker.Doing == DutyKind.Rite ? "Brainwashed" : "Trust")} {Progress(worker)}%";
            });
        }

        foreach (Person person in duties.Ready.Take(named))
        {
            int id = person.Id;
            Person? leader = duties.Best(DutyKind.Rite, id);
            into.Small($"Hold rites for {person.Name}", () =>
            {
                if (duties.Best(DutyKind.Rite, id) is Person worker)
                {
                    duties.Assign(worker, DutyKind.Rite, id);
                }
            }, leader is null ? "Nobody can lead it." : null, "They are ready for it.").ClipText = true;
        }
    }

    private void Show(int person)
    {
        attention.PickPerson(person);
        attention.Watch(person);
    }

    private IEnumerable<Person> Winning()
        => session.State.People.Where(person => person.Doing is DutyKind kind && catalog.Get(kind).ForPerson);

    private int Progress(Person person)
    {
        Person subject = session.State.People[person.Subject];
        return (int)(person.Doing == DutyKind.Rite ? subject.Brainwash : subject.Confidence);
    }

    // Everybody's duties together, and the attention they draw.
    private List<RateFigure> Totals()
    {
        List<RateFigure> totals = [.. duties.Hourly().OrderBy(total => total.Key).Select(total => new RateFigure { Icon = total.Key.Icon, Amount = total.Value })];
        double heat = duties.Notice() * rules.Pace / 24;
        if (unlocks.Has(Feature.Heat) && heat > 0)
        {
            totals.Add(new() { Icon = Icon.Heat, Amount = heat });
        }

        return totals;
    }

    private string Together(RateFigure figure)
        => figure.Icon == Icon.Heat
            ? $"{figure.Icon.Named} from all duties together. Cools by {daily.Forecast().Cooling:0}{figure.Icon.Glyph} each midnight."
            : $"{figure.Icon.Named} from all duties together.";
}
