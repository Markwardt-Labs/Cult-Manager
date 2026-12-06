namespace Markwardt.CultManager;

/// <summary>
/// The page of the people being won over, each with the next thing to do about them.
/// </summary>
internal interface IProspectsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class ProspectsPage(IGameSession session, IAttention attention, IDutyCatalog catalog, IDuties duties, IDutyRules rules, IRecruiting recruiting, ILivery livery, INeeds needs, ICourtship courtship) : IProspectsPage
{
    private readonly Approach[] steps = [Approach.Present, Approach.Meal, Approach.Coffee, Approach.Talk];
    private readonly int batch = 25;
    private readonly int likeliest = 5;
    private readonly List<Action> live = [];
    private int shown = 25;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Prospects;

    /// <inheritdoc />
    public string Title => "Prospects";

    /// <inheritdoc />
    public string Aside => $"{Known().Count()}";

    /// <inheritdoc />
    public string About => "People you have met who have not joined. The open ones are easiest.";

    /// <inheritdoc />
    public string Signature()
    {
        // Only what adds, removes or reorders anything: what merely reads differently is updated in place.
        IReadOnlyList<Person> listed = courtship.Listed;
        string recruiters = string.Join(',', Recruiters().Select(person => $"{person.Id}{person.Rounds}"));
        return $"{courtship.Open}|{Known().Any()}|{string.Join(',', listed.Select(person => person.Id))}|{recruiters}|{string.Join(',', Shown(listed).Select(person => $"{person.Id}.{person.Look}"))}";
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
        if (!Known().Any())
        {
            into.Note("Nobody found yet.").Explain("Only an investigation finds anybody, such as Search the Trash.");
        }

        // Until somebody of theirs can work a list, each step is the player's own to order.
        bool listing = courtship.Open;
        IReadOnlyList<Person> listed = listing ? courtship.Listed : [];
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

        Button more = into.Small(string.Empty, () => shown += batch);
        Keep(() =>
        {
            int unshown = Known().Count(person => !seen.Contains(person.Id));
            more.Visible = unshown > 0;
            more.Text = $"Show more ({unshown} left)";
        });
    }

    // The place is that on the list, or -1 for somebody not on it.
    private void Prospect(VBoxContainer card, Person person, int place, int listed, bool listing)
    {
        HBoxContainer row = card.Row(6);
        row.AddChild(UiExtensions.Picture(livery.Likeness(person.Face), new Vector2(24, 40)));
        VBoxContainer words = row.Column(1);
        Label name = words.Line(string.Empty);
        Label about = words.Note(string.Empty);
        (ProgressBar bar, Label trust) = words.Meter(0, string.Empty);
        Label reluctant = words.Note(string.Empty, Palette.Bad);
        Label standing = card.Note(string.Empty);
        Label work = card.Note(string.Empty, Palette.Gold);

        // What the buttons act on is what they were last made to say.
        Person? worker = null;
        (DutyKind Kind, Approach Approach, Person Worker)? offer = null;
        HBoxContainer actions = card.Row();
        actions.Small("Find", () =>
        {
            attention.PickPerson(person.Id);
            attention.Watch(person.Id);
        });
        Button stop = actions.Small("Stop", () =>
        {
            if (worker is not null)
            {
                duties.Stop(worker);
            }
        });
        Button send = actions.Small(string.Empty, () =>
        {
            if (offer is (DutyKind kind, Approach approach, Person by))
            {
                duties.Assign(by, kind, person.Id, approach);
            }
        });

        actions.Spring();
        if (place >= 0)
        {
            actions.Small("Up", () => courtship.Move(person, -1), place == 0 ? "Already first." : null, "See to them sooner.");
            actions.Small("Down", () => courtship.Move(person, 1), place == listed - 1 ? "Already last." : null, "See to them later.");
            actions.Small("Unlist", () => courtship.Remove(person), tooltip: "Take them off the list. Whoever is seeing to them finishes first.");
        }
        else if (listing)
        {
            actions.Small("List", () => courtship.Add(person), tooltip: "Put them at the end of the list.");
        }

        Keep(() =>
        {
            worker = duties.Worker(person.Id);
            // The list decides what the listed get next; ordering by hand is left to their own page.
            offer = worker is null && place < 0 ? Next(person) : null;
            name.Text = place < 0 ? person.Name : $"{place + 1}. {person.Name}";
            string lack = needs.Read(person) is Lack read ? $" {read.Short}." : string.Empty;
            about.Text = $"{person.Title}. {person.Mind}.{lack}";
            string? reluctance = recruiting.Reluctance(person);
            Say(reluctant, reluctance ?? string.Empty);
            bar.Visible = reluctance is null;
            // Once the rites have begun it is how far they have taken that matters.
            bool washing = person.Brainwash > 0;
            bar.Value = washing ? person.Brainwash : person.Confidence;
            trust.Text = washing ? $"Trust {(int)person.Confidence}%, brainwashed {(int)person.Brainwash}%" : $"Trust {(int)person.Confidence}%";
            // Who is listed is told where they stand.
            Say(standing, worker is null && place >= 0 ? courtship.Standing(person) : worker is null && offer is null && reluctance is null ? "Nobody can see to them now." : string.Empty);
            string waiting = worker is not null && duties.Waiting(worker) is string reason ? $" {reason}" : string.Empty;
            Say(work, worker is null ? string.Empty : $"{(worker.IsProphet ? "You" : worker.Name)}: {duties.Words(worker)}.{waiting}");
            stop.Visible = worker is not null;
            Gate(stop, null, worker?.Stopping ?? string.Empty);
            send.Visible = offer is not null;
            if (offer is (DutyKind kind, Approach approach, Person by))
            {
                double price = kind == DutyKind.Rite ? catalog.Get(kind).Uses[Goods.Funds] * rules.Pace : rules.Price(approach) * rules.Pace;
                string label = kind == DutyKind.Rite ? catalog.Get(kind).Name : catalog.Get(approach).Name;
                send.Text = price > 0 ? $"{label}  {new RateFigure { Icon = Icon.Funds, Amount = -price }.Text}" : label;
                string description = kind == DutyKind.Rite ? catalog.Get(kind).Description : catalog.Get(approach).Description;
                string leaving = by.Doing is null ? string.Empty : $", leaving off what {(by.IsProphet ? "you are" : "they are")} at";
                Gate(send, rules.Short(kind, approach), $"{description} {(by.IsProphet ? "You see" : $"{by.Name} sees")} to it{leaving}.");
            }
        });
    }

    private void List(VBoxContainer into, IReadOnlyList<Person> listed)
    {
        VBoxContainer card = into.Card();
        HBoxContainer header = card.Row();
        header.Line("The list", "Section").Explain("Line people up and your Acolytes see to them one after another, from talk to joining: talk, treats and rites.");
        header.Tag($"{listed.Count} lined up", "Faint");
        HFlowContainer actions = card.Flow();
        foreach (Person recruiter in Recruiters())
        {
            string first = recruiter.Name.Split(' ')[0];
            if (recruiter.Rounds)
            {
                Label words = card.Note(string.Empty, Palette.Gold);
                Keep(() => words.Text = $"{recruiter.Name}: {courtship.Words(recruiter)}");
                actions.Small($"Call {first} off the list", () => courtship.End(recruiter), tooltip: "Whatever is under way is finished first.");
            }
            else if (listed.Count > 0)
            {
                Button begin = actions.Small($"Send {first} down it", () => courtship.Begin(recruiter));
                Keep(() => Gate(begin, courtship.RoundsRefusal(recruiter), "One after another, from talk to joining. Between visits they go on with what they were doing, or beg."));
            }
        }

        Button add = actions.Small("Add the likeliest", () =>
        {
            foreach (Person person in courtship.Likeliest(likeliest))
            {
                courtship.Add(person);
            }
        });
        Keep(() => Gate(add, courtship.Likeliest(likeliest).Count == 0 ? "Nobody else you know would listen yet." : null, $"The {likeliest} furthest along and easiest of those you know."));
        if (listed.Count > 0)
        {
            actions.Twice("Clear", () =>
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
        button.TooltipText = (refusal ?? tooltip).Wrapped;
    }

    private IEnumerable<Person> Recruiters()
        => session.State.Followers.Where(rules.Trusted);

    // The listed come first and in their order; the rest by how far along they are.
    private IEnumerable<Person> Shown(IReadOnlyList<Person> listed)
        => [.. listed, .. Known()
            .Where(person => !listed.Contains(person))
            .OrderByDescending(person => recruiting.Reluctance(person) is null)
            .ThenByDescending(person => person.Brainwash)
            .ThenByDescending(person => person.Confidence)
            .ThenByDescending(person => person.Susceptibility)
            .ThenBy(person => person.Id)
            .Take(Math.Max(0, shown - listed.Count))];

    private IEnumerable<Person> Known()
        => session.State.People.Where(person => person.Known && !person.IsFollower && !person.IsProphet && !person.Gone);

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
