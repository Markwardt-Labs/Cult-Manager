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
    public string Signature()
    {
        Mood mood = daily.Spirits();
        double change = mood.Change;
        // Loyalty and what each is about change by the minute, and are updated in place.
        return $"{order}|{flock.Capacity}|{session.State.Cult.ReputationLevel}|{string.Join(',', Members().Select(person => $"{person.Id}{person.Rank}{string.Join('.', person.Skills)}{person.Loyalty < flock.Shaky}{Raising(person)}"))}|{duties.Idle}|{change}|{mood.Troubles}";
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
        into.Heading($"The Faithful: {flock.Count} of {flock.Capacity}");
        into.Text("Followers keep their jobs. They bring the cult money and goods only through what you set them to.", "Faint");
        if (flock.Count >= flock.Capacity)
        {
            into.Text($"No room for more. {flock.Remedy} Casting out is done from their page.", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
        }

        // Worked out once, as it is the same for everybody and takes some working out.
        Mood mood = daily.Spirits();
        double change = mood.Change;
        if (unlocks.Has(Feature.Accounts) && flock.Count > 0)
        {
            string why = change < 0 ? $" Weighing on them: {mood.Troubles}." : string.Empty;
            into.Text($"Loyalty at midnight: {change:+0;-0;0} each.{why}", "Faint").AddThemeColorOverride("font_color", change < 0 ? Palette.Bad : Palette.Bone);
        }

        Orders(into);
        Sorting(into);

        foreach (Person person in Members())
        {
            HBoxContainer row = into.Card().Row(8);
            row.AddChild(UiExtensions.Picture(livery.Likeness(person.Face), new Vector2(24, 40)));
            VBoxContainer words = row.Column(0);
            string rank = person.Rank switch
            {
                Rank.Acolyte => "  (Acolyte)",
                Rank.HighPriest => "  (High Priest)",
                _ => string.Empty,
            };
            words.Text(person.Name + rank);
            if (!person.IsProphet)
            {
                Label standing = words.Text(string.Empty, "Faint");
                Person member = person;
                Keep(() => standing.Text = $"{member.Title}. Loyalty {(int)member.Loyalty}%{(Leaving(member, change) ? ", leaving tonight" : string.Empty)}");
                if (person.Loyalty < flock.Shaky)
                {
                    standing.AddThemeColorOverride("font_color", Palette.Bad);
                }
            }

            if (unlocks.Has(Feature.Skills))
            {
                words.Text(string.Join(", ", Enum.GetValues<Skill>().Select(skill => $"{skill} {person.Level(skill)}")), "Faint");
            }

            Label doing = words.Text(string.Empty, "Faint");
            Person busy = person;
            Keep(() =>
            {
                doing.Text = busy.Status(session.State.Minutes, duties.Words(busy));
                if (busy.Doing is not null)
                {
                    doing.AddThemeColorOverride("font_color", Palette.Gold);
                }
                else
                {
                    doing.RemoveThemeColorOverride("font_color");
                }
            });

            if (Raising(person) is { Length: > 0 })
            {
                Person raised = person;
                (int money, int essence) = arts.Cost(person.Rank + 1);
                string title = person.Rank == Rank.Follower ? "Acolyte" : "High Priest";
                string price = $"Costs {money.Dollars} and {essence} essence.";
                // The price is wanted all the more by whoever cannot yet pay it.
                words.Action($"Raise to {title}", () => arts.Promote(raised), arts.PromoteRefusal(person) is not string refusal ? null : refusal.StartsWith("Needs ", StringComparison.Ordinal) ? refusal : $"{refusal} {price}", price).ClipText = true;
            }

            row.Action("Find", () =>
            {
                attention.PickPerson(person.Id);
                attention.Watch(person.Id);
            });
        }
    }

    private void Orders(VBoxContainer into)
    {
        if (!unlocks.Has(Feature.Duties) || !session.State.Followers.Any())
        {
            return;
        }

        VBoxContainer card = into.Card();
        card.Text(duties.Idle == 0 ? "Every follower has a duty." : $"Followers with no duty: {duties.Idle}.");
        card.Action("Open duties", () => attention.Toggle(PageKind.Duties));
    }

    // A handful can be taken in at a glance.
    private void Sorting(VBoxContainer into)
    {
        if (flock.Count < sortable)
        {
            return;
        }

        VBoxContainer card = into.Card();
        card.Text("Sort by", "Faint");
        GridContainer choices = new() { Columns = 3 };
        card.AddChild(choices);
        foreach (FlockOrder choice in Enum.GetValues<FlockOrder>().Where(choice => choice < FlockOrder.Charm || unlocks.Has(Feature.Skills)))
        {
            FlockOrder wanted = choice;
            Button button = choices.Action(wanted.ToString(), () => order = wanted, tooltip: Meaning(wanted));
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ThemeTypeVariation = order == wanted ? "Chosen" : string.Empty;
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
