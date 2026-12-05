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

    /// <inheritdoc />
    public PageKind Kind => PageKind.Prospects;

    /// <inheritdoc />
    public string Signature()
    {
        string list = $"{string.Join(',', courtship.Listed.Select(person => $"{person.Id}{courtship.Standing(person)}"))}|{string.Join(',', Recruiters().Select(person => $"{person.Id}{courtship.Words(person)}{courtship.RoundsRefusal(person)}"))}|{courtship.Likeliest(likeliest).Count}|{unlocks.Has(Feature.Faithful)}";
        return $"{Known().Count()}|{list}|{string.Join(',', Shown().Select(person => $"{person.Id}:{person.Known}:{(int)person.Confidence}:{(int)person.Brainwash}:{Offer(person)}:{recruiting.Reluctance(person)}:{(duties.Worker(person.Id) is Person worker ? $"{worker.Id}{duties.Words(worker)}{duties.Waiting(worker)}" : string.Empty)}:{Voucher(person)}:{needs.Read(person)?.Short}:{timetable.Occupied(person, session.State.Minutes)}"))}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        int known = Known().Count();
        into.Heading($"Prospects: {known}");
        into.Text("People you have met who have not joined. The open ones are easiest.", "Faint");
        if (known == 0)
        {
            into.Text("Nobody yet. Click somebody in town and Talk to them.", "Faint");
        }

        // The list only means something once it can take somebody all the way.
        bool listing = unlocks.Has(Feature.Faithful);
        if (listing)
        {
            List(into);
        }

        List<Person> listed = [.. courtship.Listed];
        foreach (Person person in Shown())
        {
            VBoxContainer card = into.Card();
            HBoxContainer row = card.Row(8);
            row.AddChild(UiExtensions.Picture(livery.Likeness(person.Look), new Vector2(24, 40)));
            VBoxContainer words = row.Column(0);
            int place = listed.IndexOf(person);
            words.Text(place < 0 ? person.Name : $"{place + 1}. {person.Name}");
            string lack = needs.Read(person) is Lack read ? $" {read.Short}." : string.Empty;
            words.Text(person.Known ? $"{person.Title}. {person.Mind}.{lack}" : $"{person.Title}. A stranger.", "Faint");
            string wash = person.Brainwash > 0 ? $", brainwashed {(int)person.Brainwash}%" : string.Empty;
            words.Text(recruiting.Reluctance(person) ?? $"Trust {(int)person.Confidence}%{wash}", "Faint");

            if (Voucher(person) is string voucher)
            {
                words.Text(voucher, "Faint").AddThemeColorOverride("font_color", Palette.Good);
            }

            Person? worker = duties.Worker(person.Id);
            // Who is listed is told where they stand; the rest only when they cannot be had.
            if (worker is null && (place >= 0 ? courtship.Standing(person) : timetable.Occupied(person, session.State.Minutes)) is string standing)
            {
                card.Text(standing, "Faint");
            }

            if (worker is not null)
            {
                string waiting = duties.Waiting(worker) is string reason ? $" {reason}" : string.Empty;
                card.Text($"{(worker.IsProphet ? "You" : worker.Name)}: {duties.Words(worker)}.{waiting}", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
            }

            HBoxContainer actions = card.Row();
            actions.Action("Find", () =>
            {
                attention.PickPerson(person.Id);
                attention.Watch(person.Id);
            });
            if (worker is not null)
            {
                actions.Action("Stop", () => duties.Stop(worker), tooltip: worker.Stopping);
            }
            // The list decides what the listed get next; ordering by hand is left to their own page.
            else if (place < 0 && Next(person) is (DutyKind kind, Approach approach, Person by))
            {
                string name = kind == DutyKind.Rite ? catalog.Get(kind).Name : catalog.Get(approach).Name;
                string description = kind == DutyKind.Rite ? catalog.Get(kind).Description : catalog.Get(approach).Description;
                string leaving = by.Doing is null ? string.Empty : $", leaving off what {(by.IsProphet ? "you are" : "they are")} at";
                actions.Action(name, () => duties.Assign(by, kind, person.Id, approach), rules.Short(kind, approach), $"{description} {(by.IsProphet ? "You see" : $"{by.Name} sees")} to it{leaving}.");
            }

            if (place >= 0)
            {
                actions.Action("Up", () => courtship.Move(person, -1), place == 0 ? "Already first." : null, "See to them sooner.");
                actions.Action("Down", () => courtship.Move(person, 1), place == listed.Count - 1 ? "Already last." : null, "See to them later.");
                actions.Action("Unlist", () => courtship.Remove(person), tooltip: "Take them off your list. Whoever is seeing to them finishes first.");
            }
            else if (listing)
            {
                actions.Action("List", () => courtship.Add(person), tooltip: "Put them at the end of your list.");
            }
        }

        int unshown = Known().Except(Shown()).Count();
        if (unshown > 0)
        {
            into.Text($"And {unshown} more.", "Faint");
        }
    }

    private void List(VBoxContainer into)
    {
        VBoxContainer card = into.Card();
        IReadOnlyList<Person> listed = courtship.Listed;
        card.Text("Your list", "Heading");
        card.Text(listed.Count == 0
            ? "Line people up and they are seen to one after another: talk, treats and rites, passing over whoever is asleep or at work."
            : $"{listed.Count} lined up, each to be taken all the way to joining.", "Faint");
        foreach (Person recruiter in Recruiters())
        {
            string first = recruiter.Name.Split(' ')[0];
            if (courtship.Words(recruiter) is string words)
            {
                card.Text(recruiter.IsProphet ? words : $"{recruiter.Name}: {words}", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
                card.Action(recruiter.IsProphet ? "Leave your list" : $"Call {first} off the list", () => courtship.End(recruiter), tooltip: "Whatever is under way is finished first.").ClipText = true;
            }
            else if (listed.Count > 0)
            {
                card.Action(recruiter.IsProphet ? "Work down it yourself" : $"Send {first} down it", () => courtship.Begin(recruiter), courtship.RoundsRefusal(recruiter), "Between visits they go on with what they were doing, or beg.").ClipText = true;
            }
        }

        HBoxContainer row = card.Row();
        IReadOnlyList<Person> likely = courtship.Likeliest(likeliest);
        row.Action("Add the likeliest", () =>
        {
            foreach (Person person in likely)
            {
                courtship.Add(person);
            }
        }, likely.Count == 0 ? "Nobody else you know would listen yet." : null, $"The {likeliest} furthest along and easiest of those you know.");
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

    private IEnumerable<Person> Recruiters()
        => session.State.People.Where(person => (person.IsProphet || person.IsFollower) && rules.Trusted(person));

    // The listed come first and in their order, strangers among them too.
    private IEnumerable<Person> Shown()
    {
        IReadOnlyList<Person> listed = courtship.Listed;
        return [.. listed, .. Known().Where(person => !listed.Contains(person)).Take(Math.Max(0, shown - listed.Count))];
    }

    private IEnumerable<Person> Known()
        => session.State.People
            .Where(person => person.Known && !person.IsFollower && !person.IsProphet && !person.Gone)
            .OrderByDescending(person => recruiting.Reluctance(person) is null)
            .ThenByDescending(person => person.Brainwash)
            .ThenByDescending(person => person.Confidence)
            .ThenByDescending(circles.Sway)
            .ThenByDescending(person => person.Susceptibility)
            .ThenBy(person => person.Id);

    private string? Voucher(Person person)
        => circles.Vouchers(person) switch
        {
            [] => null,
            [Person only] => $"{only.Name} vouches for you",
            IReadOnlyList<Person> several => $"{several[0].Name} and {several.Count - 1} more vouch for you",
        };

    // Who would be sent and how, as far as the button shows it.
    private string Offer(Person person)
        => Next(person) is (DutyKind kind, Approach approach, Person by) ? $"{kind}{approach}{by.Id}{by.Doing is null}{rules.Short(kind, approach)}" : string.Empty;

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
