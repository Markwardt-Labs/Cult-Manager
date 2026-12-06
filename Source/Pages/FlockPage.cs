namespace Markwardt.CultManager;

/// <summary>
/// The page listing the faithful.
/// </summary>
internal interface IFlockPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class FlockPage(IGameSession session, IAttention attention, IFlock flock, IUnlocks unlocks, ILivery livery, IDuties duties, IDailyRound daily, IDarkArts arts) : IFlockPage
{
    private readonly List<Action> live = [];
    private readonly int sortable = 5;
    private FlockOrder order;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Flock;

    /// <inheritdoc />
    public string Title => "The Faithful";

    /// <inheritdoc />
    public string Aside => $"{flock.Count} of {flock.Capacity}";

    /// <inheritdoc />
    public string About => $"Followers keep their jobs. They bring the cult {Icon.Funds.Glyph} and goods only through what you set them to.";

    /// <inheritdoc />
    public string Signature()
    {
        Mood mood = daily.Spirits();
        double change = mood.Change;
        // Loyalty and what each is about change by the minute, and are updated in place.
        return $"{order}|{flock.Capacity}|{session.State.Cult.ReputationLevel}|{string.Join(',', Members().Select(person => $"{person.Id}{person.Rank}{string.Join('.', person.Skills)}{person.Loyalty < flock.Shaky}{Raising(person)}"))}|{change}|{mood.Troubles}";
    }

    /// <inheritdoc />
    public void Update()
    {
        foreach (Action refresh in live)
        {
            refresh();
        }
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        live.Clear();
        if (flock.Count >= flock.Capacity)
        {
            into.Note("No room for more.", Palette.Gold).Explain($"{flock.Remedy} Casting out is done from their page.");
        }

        // Worked out once, as it is the same for everybody and takes some working out.
        Mood mood = daily.Spirits();
        double change = mood.Change;
        if (unlocks.Has(Feature.Accounts) && flock.Count > 0)
        {
            Label nightly = into.Note($"Loyalty at midnight: {change:+0;-0;0} each", change < 0 ? Palette.Bad : Palette.Bone);
            if (change < 0)
            {
                nightly.Explain($"Weighing on them: {mood.Troubles}.");
            }
        }

        Sorting(into);

        foreach (Person person in Members())
        {
            Member(into.Card(), person, change);
        }
    }

    private void Member(VBoxContainer card, Person person, double change)
    {
        HBoxContainer row = card.Row(6);
        row.AddChild(UiExtensions.Picture(livery.Likeness(person.Face), new Vector2(24, 40)));
        VBoxContainer words = row.Column(1);
        HBoxContainer top = words.Row();
        string rank = person.Rank switch
        {
            Rank.Acolyte => "  (Acolyte)",
            Rank.HighPriest => "  (High Priest)",
            _ => string.Empty,
        };
        top.Line(person.Name + rank);
        if (Raising(person) is { Length: > 0 })
        {
            Person raised = person;
            (int funds, int essence) = arts.Cost(person.Rank + 1);
            string title = person.Rank == Rank.Follower ? "Acolyte" : "High Priest";
            string price = $"Raise to {title}. Costs {funds.AsFunds} and {essence}{Icon.Essence.Glyph}.";
            // The price is wanted all the more by whoever cannot yet pay it.
            top.Small("Raise", () => arts.Promote(raised), arts.PromoteRefusal(person) is not string refusal ? null : refusal.StartsWith("Needs ", StringComparison.Ordinal) ? $"{refusal} {price}" : $"{price} {refusal}", price);
        }

        top.Small("Find", () =>
        {
            attention.PickPerson(person.Id);
            attention.Watch(person.Id);
        });

        Label doing = words.Note(string.Empty);
        Person busy = person;
        Keep(() =>
        {
            string status = busy.Status(session.State.Minutes, duties.Words(busy));
            doing.Text = busy.IsProphet ? status : $"{busy.Title}. {status}";
            if (busy.Doing is not null)
            {
                doing.AddThemeColorOverride("font_color", Palette.Gold);
            }
            else
            {
                doing.RemoveThemeColorOverride("font_color");
            }
        });

        if (!person.IsProphet)
        {
            (ProgressBar bar, Label loyalty) = words.Meter(person.Loyalty, string.Empty);
            Person member = person;
            Keep(() =>
            {
                bar.Value = member.Loyalty;
                loyalty.Text = $"Loyalty {(int)member.Loyalty}%{(Leaving(member, change) ? ", leaving tonight" : string.Empty)}";
            });
            if (person.Loyalty < flock.Shaky)
            {
                loyalty.AddThemeColorOverride("font_color", Palette.Bad);
            }
        }

        if (unlocks.Has(Feature.Skills))
        {
            words.Text(string.Join("   ", Enum.GetValues<Skill>().Select(skill => $"{skill} {person.Level(skill)}")), "Faint");
        }
    }

    private void Sorting(VBoxContainer into)
    {
        if (flock.Count < sortable)
        {
            return;
        }

        // One bar of equal choices, of which one is lit.
        List<FlockOrder> orders = [.. Enum.GetValues<FlockOrder>().Where(choice => choice < FlockOrder.Charm || unlocks.Has(Feature.Skills))];
        GridContainer choices = into.Grid(orders.Count);
        choices.AddThemeConstantOverride("h_separation", 1);
        foreach (FlockOrder choice in orders)
        {
            FlockOrder wanted = choice;
            Button button = choices.Small(wanted.ToString(), () => order = wanted, tooltip: $"Sort: {Meaning(wanted)}");
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ThemeTypeVariation = order == wanted ? "SmallChosen" : "Small";
        }
    }

    private string Meaning(FlockOrder choice)
        => choice switch
        {
            FlockOrder.Standing => "The wavering first, then by rank.",
            FlockOrder.Loyalty => "The least loyal first.",
            _ => $"The best at {choice.ToString().ToLowerInvariant()} first."
        };

    private void Keep(Action refresh)
    {
        refresh();
        live.Add(refresh);
    }

    // Whether they will be gone by morning if nothing changes.
    private bool Leaving(Person person, double change)
        => unlocks.Has(Feature.Accounts) && person.IsFollower && person.Loyalty + change < daily.Breaking;

    // Empty where there is no rank to offer, else why it cannot be given, or "ready".
    private string Raising(Person person)
        => unlocks.Has(Feature.Ranks) && person.IsFollower && person.Rank != Rank.HighPriest ? arts.PromoteRefusal(person) ?? "ready" : string.Empty;

    // The prophet always heads the list.
    private IEnumerable<Person> Members()
    {
        IOrderedEnumerable<Person> members = session.State.People.Where(person => person.IsProphet || person.IsFollower).OrderByDescending(person => person.IsProphet);
        return order switch
        {
            FlockOrder.Standing => members.ThenByDescending(person => person.Loyalty < flock.Shaky).ThenByDescending(person => person.Rank),
            FlockOrder.Loyalty => members.ThenBy(person => (int)person.Loyalty),
            _ => members.ThenByDescending(person => person.Level(Talent(order))).ThenByDescending(person => person.Rank)
        };
    }

    private Skill Talent(FlockOrder choice)
        => choice switch
        {
            FlockOrder.Charm => Skill.Charm,
            FlockOrder.Stealth => Skill.Stealth,
            FlockOrder.Muscle => Skill.Muscle,
            _ => Skill.Occult
        };
}
