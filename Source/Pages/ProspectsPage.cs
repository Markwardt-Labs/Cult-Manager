namespace Markwardt.CultManager;

/// <summary>
/// The page of the people being won over, each with the next thing to do about them.
/// </summary>
internal interface IProspectsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class ProspectsPage(IGameSession session, IAttention attention, IDutyCatalog catalog, IDuties duties, IRecruiting recruiting, ILivery livery, ICircles circles, INeeds needs) : IProspectsPage
{
    private readonly Approach[] steps = [Approach.Present, Approach.Meal, Approach.Coffee, Approach.Talk];
    private readonly int shown = 25;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Prospects;

    /// <inheritdoc />
    public string Signature()
        => $"{Known().Count()}|{string.Join(',', Known().Take(shown).Select(person => $"{person.Id}:{(int)person.Confidence}:{(int)person.Brainwash}:{Next(person)}:{(duties.Worker(person.Id) is Person worker ? $"{worker.Id}{duties.Words(worker)}{duties.Waiting(worker)}" : string.Empty)}:{Voucher(person)}:{needs.Read(person)?.Short}"))}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        List<Person> known = [.. Known()];
        into.Heading($"Prospects: {known.Count}");
        into.Text("People you have met who have not joined. The open ones are easiest.", "Faint");
        if (known.Count == 0)
        {
            into.Text("Nobody yet. Click somebody in town and Talk to them.", "Faint");
        }

        foreach (Person person in known.Take(shown))
        {
            VBoxContainer card = into.Card();
            HBoxContainer row = card.Row(8);
            row.AddChild(UiExtensions.Picture(livery.Likeness(person.Look), new Vector2(24, 40)));
            VBoxContainer words = row.Column(0);
            words.Text(person.Name);
            string lack = needs.Read(person) is Lack read ? $" {read.Short}." : string.Empty;
            words.Text($"{person.Title}. {person.Mind}.{lack}", "Faint");
            string wash = person.Brainwash > 0 ? $", brainwashed {(int)person.Brainwash}%" : string.Empty;
            words.Text(recruiting.Reluctance(person) is null ? $"Trust {(int)person.Confidence}%{wash}" : "Out of your reach for now", "Faint");

            if (Voucher(person) is string voucher)
            {
                words.Text(voucher, "Faint").AddThemeColorOverride("font_color", Palette.Good);
            }

            Person? worker = duties.Worker(person.Id);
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
                actions.Action("Stop", () => duties.Stop(worker));
            }
            else if (Next(person) is (DutyKind kind, Approach approach, Person by))
            {
                string name = kind == DutyKind.Rite ? catalog.Get(kind).Name : catalog.Get(approach).Name;
                string description = kind == DutyKind.Rite ? catalog.Get(kind).Description : catalog.Get(approach).Description;
                string leaving = by.Doing is null ? string.Empty : $", leaving off what {(by.IsProphet ? "you are" : "they are")} at";
                actions.Action(name, () => duties.Assign(by, kind, person.Id, approach), tooltip: $"{description} {(by.IsProphet ? "You see" : $"{by.Name} sees")} to it{leaving}.");
            }
        }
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
