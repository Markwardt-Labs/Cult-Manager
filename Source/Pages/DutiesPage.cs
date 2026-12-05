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

    /// <inheritdoc />
    public PageKind Kind => PageKind.Duties;

    /// <inheritdoc />
    public string Signature()
    {
        string general = string.Join(';', duties.Offered.Select(kind => $"{kind}{duties.Refusal(session.State.Prophet, kind)}{rules.Rate(kind)}{string.Join(',', duties.Doing(kind).Select(person => $"{person.Id}{duties.Waiting(person)}"))}"));
        string winning = string.Join(';', Winning().Select(person => $"{person.Id}{duties.Words(person)}{duties.Waiting(person)}{Progress(person)}"));
        return $"{general}|{winning}|{duties.Idle}|{session.State.Followers.Count(rules.Trusted)}|{unlocks.Has(Feature.Ranks)}|{session.State.Followers.Count()}|{Totals()}|{Notice()}|{string.Join(',', duties.Ready.Select(person => person.Id))}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading("Duties");
        into.Text("Whoever has a duty keeps at it, day and night, until you say otherwise.", "Faint");
        int followers = session.State.Followers.Count();
        into.Text(followers == 0 ? "You have no followers yet. You can still take up a duty yourself."
            : duties.Idle == 0 ? "Every follower has a duty."
            : $"{duties.Idle} of {followers} followers {(duties.Idle == 1 ? "is" : "are")} idle.", "Faint");

        if (Totals() is { Length: > 0 } totals)
        {
            into.Text($"All told, each hour: {totals}.", "Faint").AddThemeColorOverride("font_color", Palette.Good);
        }

        if (Notice() is { Length: > 0 } notice)
        {
            into.Text(notice, "Faint").AddThemeColorOverride("font_color", Palette.Bad);
        }

        foreach (DutyKind kind in duties.Offered)
        {
            General(into.Card(), kind);
        }

        if (session.State.Followers.Any(person => person.Doing is not null))
        {
            into.Action("Stop all followers", duties.StopAll);
        }

        People(into);
    }

    private void General(VBoxContainer card, DutyKind kind)
    {
        DutyDefinition duty = catalog.Get(kind);
        IReadOnlyList<Person> workers = duties.Doing(kind);
        int followers = workers.Count(person => !person.IsProphet);
        Person prophet = session.State.Prophet;
        card.Text(duty.Name, "Heading");
        card.Text(duty.Description, "Faint");
        if (rules.Rate(kind) is { Length: > 0 } rate)
        {
            card.Text(rate, "Faint");
        }

        // What no follower may do yet has nothing to count them with.
        bool open = duty.Leader != Leader.Trusted || followers > 0 || session.State.Followers.Any(rules.Trusted);
        if (!open)
        {
            card.Text(unlocks.Has(Feature.Ranks) ? "Only you or an Acolyte can do this." : "Only you can do this, until followers can be raised.", "Faint");
        }

        if (duty.Followers > 0 && rules.Unfit(prophet, kind) is string unbacked)
        {
            card.Text(unbacked, "Faint").AddThemeColorOverride("font_color", Palette.Gold);
        }

        HBoxContainer row = card.Row();
        if (open)
        {
            Button fewer = row.Action("-", () => duties.Remove(kind), followers == 0 ? "No follower is doing this." : null, "Take one follower off it.");
            fewer.CustomMinimumSize = new Vector2(30, 0);
            row.Tag($"{followers}").CustomMinimumSize = new Vector2(24, 0);
            Button more = row.Action("+", () => duties.Add(kind), Refusal(kind), "Give it to an idle follower.");
            more.CustomMinimumSize = new Vector2(30, 0);
        }

        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        if (prophet.Doing == kind)
        {
            row.Action("Stop yourself", () => duties.Stop(prophet), tooltip: prophet.Stopping);
        }
        else
        {
            row.Action("Do it yourself", () => duties.Assign(prophet, kind), duties.Refusal(prophet, kind));
        }

        foreach (Person person in workers.Take(named))
        {
            int id = person.Id;
            string waiting = duties.Waiting(person) is string reason ? $": {reason}" : string.Empty;
            Button button = card.Action($"{(person.IsProphet ? "You" : person.Name)}{waiting}", () => Show(id), tooltip: $"{(person.IsProphet ? "You" : person.Name)}{waiting}");
            button.ClipText = true;
        }

        if (workers.Count > named)
        {
            card.Text($"And {workers.Count - named} more.", "Faint");
        }

        if (duties.Idle > 1 && duty.Leader != Leader.Trusted && Refusal(kind) is null)
        {
            card.Action($"All idle followers ({duties.Idle})", () => duties.AssignRest(kind));
        }
    }

    // Why no idle follower can be given it.
    private string? Refusal(DutyKind kind)
    {
        List<Person> idle = [.. session.State.Followers.Where(person => person.Doing is null)];
        return idle.Count == 0 ? "No follower is idle."
            : idle.Any(person => duties.Refusal(person, kind) is null) ? null
            : duties.Refusal(idle[0], kind);
    }

    private void People(VBoxContainer into)
    {
        if (!unlocks.Has(Feature.Prospects))
        {
            return;
        }

        into.Heading("Winning people");
        List<Person> winning = [.. Winning()];
        if (winning.Count == 0)
        {
            into.Text("Nobody is being worked on. Choose somebody on the Prospects panel, or click them in town.", "Faint");
        }

        foreach (Person person in winning)
        {
            VBoxContainer card = into.Card();
            card.Text($"{(person.IsProphet ? "You" : person.Name)}: {duties.Words(person)}");
            if (duties.Waiting(person) is string waiting)
            {
                card.Text(waiting, "Faint").AddThemeColorOverride("font_color", Palette.Gold);
            }

            card.AddChild(new ProgressBar { Value = Progress(person), ShowPercentage = false, CustomMinimumSize = new Vector2(0, 6) });
            HBoxContainer row = card.Row();
            int subject = person.Subject;
            row.Action("Find them", () => Show(subject));
            row.Action("Stop", () => duties.Stop(person), tooltip: person.Stopping);
        }

        foreach (Person person in duties.Ready.Take(named))
        {
            int id = person.Id;
            Person? leader = duties.Best(DutyKind.Rite, id);
            into.Action($"Hold rites for {person.Name}", () =>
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
            ? $"Police attention +{(notice * 24).ToString("0", CultureInfo.InvariantCulture)} a day if kept up; it cools by {daily.Forecast().Cooling:0} each midnight."
            : string.Empty;
    }
}
