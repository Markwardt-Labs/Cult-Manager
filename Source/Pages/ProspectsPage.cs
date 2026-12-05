namespace Markwardt.CultManager;

/// <summary>
/// The page of the people being won over, each with the next thing to do about them.
/// </summary>
internal interface IProspectsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class ProspectsPage(IGameSession session, IAttention attention, IDutyCatalog catalog, IDuties duties, IDutyRules rules, IRecruiting recruiting, ILivery livery, ICircles circles, INeeds needs, ITimetable timetable, IUnlocks unlocks, ICourtship courtship) : IProspectsPage
{
    private readonly Approach[] steps = [Approach.Present, Approach.Meal, Approach.Coffee, Approach.Talk];
    private readonly int shown = 25;
    private readonly int likeliest = 5;
    private readonly List<Action> live = [];

    /// <inheritdoc />
    public PageKind Kind => PageKind.Prospects;

    /// <inheritdoc />
    public string Signature()
    {
        // Only what adds, removes or reorders anything: what merely reads differently is updated in place.
        IReadOnlyList<Person> listed = courtship.Listed;
        string recruiters = string.Join(',', Recruiters().Select(person => $"{person.Id}{person.Rounds}"));
        return $"{unlocks.Has(Feature.Faithful)}|{Known().Any()}|{string.Join(',', listed.Select(person => person.Id))}|{recruiters}|{string.Join(',', Shown(listed).Select(person => $"{person.Id}.{person.Look}"))}";
    }

    /// <inheritdoc />
    public void Update()
    {
        // A button held down must not come to do something else under the pointer.
        if (Input.IsMouseButtonPressed(MouseButton.Left))
        {
            return;
        }

        foreach (Action change in live)
        {
            change();
        }
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        live.Clear();
        Label heading = into.Heading(string.Empty);
        into.Text("People you have met who have not joined. The open ones are easiest.", "Faint");
        if (!Known().Any())
        {
            into.Text("Nobody yet. Click somebody in town and Talk to them.", "Faint");
        }

        // The list only means something once it can take somebody all the way.
        bool listing = unlocks.Has(Feature.Faithful);
        IReadOnlyList<Person> listed = courtship.Listed;
        if (listing)
        {
            List(into, listed);
        }

        List<int> places = [.. listed.Select(person => person.Id)];
        HashSet<int> seen = [];
        foreach (Person person in Shown(listed))
        {
            seen.Add(person.Id);
            Prospect(into.Card(), person, places.IndexOf(person.Id), places.Count, listing);
        }

        Label more = into.Text(string.Empty, "Faint");
        Keep(() =>
        {
            heading.Text = $"Prospects: {Known().Count()}";
            int unshown = Known().Count(person => !seen.Contains(person.Id));
            Say(more, unshown > 0 ? $"And {unshown} more." : string.Empty);
        });
    }

    // The place is that on the list, or -1 for somebody not on it.
    private void Prospect(VBoxContainer card, Person person, int place, int listed, bool listing)
    {
        HBoxContainer row = card.Row(8);
        row.AddChild(UiExtensions.Picture(livery.Likeness(person.Look), new Vector2(24, 40)));
        VBoxContainer words = row.Column(0);
        Label name = words.Text(string.Empty);
        Label about = words.Text(string.Empty, "Faint");
        Label trust = words.Text(string.Empty, "Faint");
        Label voucher = words.Text(string.Empty, "Faint");
        voucher.AddThemeColorOverride("font_color", Palette.Good);
        Label standing = card.Text(string.Empty, "Faint");
        Label work = card.Text(string.Empty, "Faint");
        work.AddThemeColorOverride("font_color", Palette.Gold);

        // What the buttons act on is what they were last made to say.
        Person? worker = null;
        (DutyKind Kind, Approach Approach, Person Worker)? offer = null;
        HBoxContainer actions = card.Row();
        actions.Action("Find", () =>
        {
            attention.PickPerson(person.Id);
            attention.Watch(person.Id);
        });
        Button stop = actions.Action("Stop", () =>
        {
            if (worker is not null)
            {
                duties.Stop(worker);
            }
        });
        Button send = actions.Action(string.Empty, () =>
        {
            if (offer is (DutyKind kind, Approach approach, Person by))
            {
                duties.Assign(by, kind, person.Id, approach);
            }
        });

        if (place >= 0)
        {
            actions.Action("Up", () => courtship.Move(person, -1), place == 0 ? "Already first." : null, "See to them sooner.");
            actions.Action("Down", () => courtship.Move(person, 1), place == listed - 1 ? "Already last." : null, "See to them later.");
            actions.Action("Unlist", () => courtship.Remove(person), tooltip: "Take them off your list. Whoever is seeing to them finishes first.");
        }
        else if (listing)
        {
            actions.Action("List", () => courtship.Add(person), tooltip: "Put them at the end of your list.");
        }

        Keep(() =>
        {
            worker = duties.Worker(person.Id);
            // The list decides what the listed get next; ordering by hand is left to their own page.
            offer = worker is null && place < 0 ? Next(person) : null;
            name.Text = place < 0 ? person.Name : $"{place + 1}. {person.Name}";
            string lack = needs.Read(person) is Lack read ? $" {read.Short}." : string.Empty;
            about.Text = person.Known ? $"{person.Title}. {person.Mind}.{lack}" : $"{person.Title}. A stranger.";
            string wash = person.Brainwash > 0 ? $", brainwashed {(int)person.Brainwash}%" : string.Empty;
            trust.Text = recruiting.Reluctance(person) ?? $"Trust {(int)person.Confidence}%{wash}";
            Say(voucher, Voucher(person) ?? string.Empty);
            // Who is listed is told where they stand; the rest only when they cannot be had.
            Say(standing, (worker is not null ? null : place >= 0 ? courtship.Standing(person) : timetable.Occupied(person, session.State.Minutes)) ?? string.Empty);
            string waiting = worker is not null && duties.Waiting(worker) is string reason ? $" {reason}" : string.Empty;
            Say(work, worker is null ? string.Empty : $"{(worker.IsProphet ? "You" : worker.Name)}: {duties.Words(worker)}.{waiting}");
            stop.Visible = worker is not null;
            Gate(stop, null, worker?.Stopping ?? string.Empty);
            send.Visible = offer is not null;
            if (offer is (DutyKind kind, Approach approach, Person by))
            {
                send.Text = kind == DutyKind.Rite ? catalog.Get(kind).Name : catalog.Get(approach).Name;
                string description = kind == DutyKind.Rite ? catalog.Get(kind).Description : catalog.Get(approach).Description;
                string leaving = by.Doing is null ? string.Empty : $", leaving off what {(by.IsProphet ? "you are" : "they are")} at";
                Gate(send, rules.Short(kind, approach), $"{description} {(by.IsProphet ? "You see" : $"{by.Name} sees")} to it{leaving}.");
            }
        });
    }

    private void List(VBoxContainer into, IReadOnlyList<Person> listed)
    {
        VBoxContainer card = into.Card();
        card.Text("Your list", "Heading");
        card.Text(listed.Count == 0
            ? "Line people up and they are seen to one after another: talk, treats and rites, passing over whoever is asleep or at work."
            : $"{listed.Count} lined up, each to be taken all the way to joining.", "Faint");
        foreach (Person recruiter in Recruiters())
        {
            string first = recruiter.Name.Split(' ')[0];
            if (recruiter.Rounds)
            {
                Label words = card.Text(string.Empty, "Faint");
                words.AddThemeColorOverride("font_color", Palette.Gold);
                Keep(() => words.Text = recruiter.IsProphet ? courtship.Words(recruiter) ?? string.Empty : $"{recruiter.Name}: {courtship.Words(recruiter)}");
                card.Action(recruiter.IsProphet ? "Leave your list" : $"Call {first} off the list", () => courtship.End(recruiter), tooltip: "Whatever is under way is finished first.").ClipText = true;
            }
            else if (listed.Count > 0)
            {
                Button begin = card.Action(recruiter.IsProphet ? "Work down it yourself" : $"Send {first} down it", () => courtship.Begin(recruiter));
                begin.ClipText = true;
                Keep(() => Gate(begin, courtship.RoundsRefusal(recruiter), "Between visits they go on with what they were doing, or beg."));
            }
        }

        HBoxContainer row = card.Row();
        Button add = row.Action("Add the likeliest", () =>
        {
            foreach (Person person in courtship.Likeliest(likeliest))
            {
                courtship.Add(person);
            }
        });
        Keep(() => Gate(add, courtship.Likeliest(likeliest).Count == 0 ? "Nobody else you know would listen yet." : null, $"The {likeliest} furthest along and easiest of those you know."));
        if (listed.Count > 0)
        {
            row.Action("Clear", () =>
            {
                foreach (Person person in courtship.Listed)
                {
                    courtship.Remove(person);
                }
            }, tooltip: "Empty the list.");
        }
    }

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

    private void Gate(Button button, string? refusal, string tooltip)
    {
        button.Disabled = refusal is not null;
        button.TooltipText = refusal ?? tooltip;
    }

    private IEnumerable<Person> Recruiters()
        => session.State.People.Where(person => (person.IsProphet || person.IsFollower) && rules.Trusted(person));

    // The listed come first and in their order, strangers among them too; the rest by how far along they are.
    private IEnumerable<Person> Shown(IReadOnlyList<Person> listed)
        => [.. listed, .. Known()
            .Where(person => !listed.Contains(person))
            .OrderByDescending(person => recruiting.Reluctance(person) is null)
            .ThenByDescending(person => person.Brainwash)
            .ThenByDescending(person => person.Confidence)
            .ThenByDescending(circles.Sway)
            .ThenByDescending(person => person.Susceptibility)
            .ThenBy(person => person.Id)
            .Take(Math.Max(0, shown - listed.Count))];

    private IEnumerable<Person> Known()
        => session.State.People.Where(person => person.Known && !person.IsFollower && !person.IsProphet && !person.Gone);

    private string? Voucher(Person person)
        => circles.Vouchers(person) switch
        {
            [] => null,
            [Person only] => $"{only.Name} vouches for you",
            IReadOnlyList<Person> several => $"{several[0].Name} and {several.Count - 1} more vouch for you",
        };

    // A rite comes first once it can be held; after that what they need, then whatever else will do.
    private (DutyKind Kind, Approach Approach, Person Worker)? Next(Person person)
    {
        if (duties.Worker(person.Id) is not null)
        {
            return null;
        }

        if (duties.Best(DutyKind.Rite, person.Id) is Person leader)
        {
            return (DutyKind.Rite, Approach.Talk, leader);
        }

        foreach (Approach approach in steps.Where(approach => approach != Approach.Present || needs.Meets(person, approach)).OrderByDescending(approach => needs.Meets(person, approach)))
        {
            if (duties.Best(DutyKind.Befriend, person.Id, approach) is Person worker)
            {
                return (DutyKind.Befriend, approach, worker);
            }
        }

        return null;
    }
}
