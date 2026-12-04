namespace Markwardt.CultManager;

/// <summary>
/// The page of the people being won over, each with the next thing to do about them.
/// </summary>
internal interface IProspectsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class ProspectsPage(IGameSession session, IAttention attention, IMissionCatalog catalog, IMissionBoard board, IRecruiting recruiting, ILivery livery, ICircles circles, INeeds needs) : IProspectsPage
{
    private readonly MissionKind[] steps = [MissionKind.Ritual, MissionKind.GiftPresent, MissionKind.GiftMeal, MissionKind.GiftCoffee, MissionKind.Chat];
    private readonly int shown = 25;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Prospects;

    /// <inheritdoc />
    public string Signature()
        => $"{Known().Count()}|{string.Join(',', Known().Take(shown).Select(person => $"{person.Id}:{(int)person.Confidence}:{(int)person.Brainwash}:{Next(person)}:{Voucher(person)}:{needs.Read(person)?.Short}"))}";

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

            HBoxContainer actions = card.Row();
            actions.Action("Find", () =>
            {
                attention.PickPerson(person.Id);
                attention.Watch(person.Id);
            });
            if (Next(person) is MissionKind kind)
            {
                int cost = board.Cost(kind);
                actions.Action(cost > 0 ? $"{catalog.Get(kind).Name} (${cost})" : catalog.Get(kind).Name, () => board.Order(kind, -1, person.Id), tooltip: catalog.Get(kind).Description);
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
    private MissionKind? Next(Person person)
        => steps
            .Where(kind => kind != MissionKind.GiftPresent || needs.Meets(person, kind))
            .OrderByDescending(kind => kind == MissionKind.Ritual)
            .ThenByDescending(kind => needs.Meets(person, kind))
            .Cast<MissionKind?>()
            .FirstOrDefault(kind => board.OrderRefusal(kind!.Value, -1, person.Id) is null);
}
