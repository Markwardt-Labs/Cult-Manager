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
    public string About => "Whoever has a duty keeps at it, day and night, until you say otherwise. \"Do it\" sends you; - and + take followers off it or put them on, and All sends every idle one. Point at a duty to read what it is.";

    /// <inheritdoc />
    public string Signature()
    {
        // Only what adds, removes or reorders anything: what merely reads differently is updated in place.
        Person prophet = session.State.Prophet;
        string general = string.Join(';', duties.Offered.Select(kind =>
        {
            IReadOnlyList<Person> workers = duties.Doing(kind);
            return $"{kind}{Open(kind, workers)}{Unbacked(kind)}{prophet.Doing == kind}{Rallying(kind)}{listed.Contains(kind)}{string.Join(',', workers.Select(person => person.Id))}";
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
        Label totals = summary.Note(string.Empty, Palette.Good);
        Keep(() => totals.Text = Totals() is { Length: > 0 } amounts ? $"Each hour: {amounts}" : string.Empty);
        if (Busy())
        {
            summary.Small("Stop all followers", duties.StopAll);
        }

        Label notice = into.Note(string.Empty, Palette.Bad);
        Keep(() => Say(notice, Notice()));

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
        title.Line(duty.Name).Explain(duty.Description);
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
        Label rate = about.Note(string.Empty);
        Keep(() => rate.Text = rules.Rate(kind));
        if (workers.Count > 0)
        {
            bool shown = listed.Contains(kind);
            Button who = about.Small(shown ? "Hide" : $"Who ({workers.Count})", () => Toggle(kind), tooltip: shown ? "Put the list away." : "List everyone doing it.");
            who.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        }

        if (Unbacked(kind) is string unbacked)
        {
            card.Note(unbacked, Palette.Gold);
        }

        if (listed.Contains(kind))
        {
            Workers(card, workers);
        }
        else
        {
            Label held = card.Note(string.Empty, Palette.Gold);
            Keep(() => Say(held, workers.Count(person => duties.Waiting(person) is not null) is int count and > 0 ? $"{count} held up." : string.Empty));
        }
    }

    private void Workers(VBoxContainer card, IReadOnlyList<Person> workers)
    {
        foreach (Person person in workers)
        {
            int id = person.Id;
            Button button = card.Link(string.Empty, () => Show(id));
            Person worker = person;
            Keep(() =>
            {
                string waiting = duties.Waiting(worker) is string reason ? $": {reason}" : string.Empty;
                button.Text = $"{(worker.IsProphet ? "You" : worker.Name)}{waiting}  \u00bb";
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

    // What stands in the prophet's way for want of followers behind them.
    private string? Unbacked(DutyKind kind)
        => catalog.Get(kind).Followers > 0 ? rules.Unfit(session.State.Prophet, kind) : null;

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
            into.Note("Nobody is being worked on. Start from the Prospects panel or by clicking somebody in town.");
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
                Say(waiting, duties.Waiting(worker) ?? string.Empty);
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

    private string Totals()
        => string.Join(", ", duties.Hourly().OrderBy(total => total.Key).Select(total =>
        {
            string sign = total.Value < 0 ? "-" : "+";
            double size = Math.Abs(total.Value);
            string amount = size.ToString(total.Key == Goods.Money && size % 1 != 0 ? "0.00" : "0.#", CultureInfo.InvariantCulture);
            return total.Key == Goods.Money ? $"{sign}${amount}" : $"{sign}{amount} {total.Key.ToString().ToLowerInvariant()}";
        }));

    private string Notice()
    {
        double notice = duties.Notice();
        return unlocks.Has(Feature.Heat) && notice > 0
            ? $"Police attention +{(notice * 24).ToString("0", CultureInfo.InvariantCulture)} a day at this rate; it cools by {daily.Forecast().Cooling:0} each midnight."
            : string.Empty;
    }
}
