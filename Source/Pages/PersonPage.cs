namespace Markwardt.CultManager;

/// <summary>
/// The page about one person: what is known of them and what can be done with them.
/// </summary>
internal interface IPersonPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class PersonPage(IGameSession session, IAttention attention, IMissionCatalog catalog, IMissionBoard board, IFlock flock, IRecruiting recruiting, IDarkArts arts, IHoldings holdings, IUnlocks unlocks, IHeadquarters headquarters, IShelf shelf, ILivery livery, IDuties duties, ICircles circles, IDailyRound daily, ILedger ledger, INeeds needs) : IPersonPage
{
    private int doubted = -1;
    private GameState? asked;
    private readonly int listed = 6;
    private readonly MissionKind[] approaches = [MissionKind.Talk, MissionKind.Chat, MissionKind.GiftCoffee, MissionKind.GiftMeal, MissionKind.GiftPresent, MissionKind.GiftLavish, MissionKind.Ritual];

    /// <inheritdoc />
    public PageKind Kind => PageKind.Person;

    /// <inheritdoc />
    public string Signature()
    {
        // A question left open in another game is not carried into this one.
        if (asked != session.State)
        {
            doubted = -1;
            asked = session.State;
        }

        if (attention.Person < 0)
        {
            return "none";
        }

        Person person = session.State.People[attention.Person];
        string actions = string.Join(',', Offered(person).Select(kind => $"{board.OrderRefusal(kind, -1, person.Id) ?? "ok"}{board.Cost(kind)}/{board.Volunteer(kind)}"));
        string duty = person.IsFollower ? $"{person.Duty}{duties.Waiting(person)}{duties.Offered.Count}{Errand(person)?.Id}" : string.Empty;
        return $"{flock.Count > 0}|{duty}|{doubted}|{person.Id}|{person.Known}|{(int)person.Confidence}|{(int)person.Brainwash}|{person.IsFollower}|{person.Gone}|{(int)person.Loyalty}|{person.Rank}|{person.Status(session.State.Minutes)}|{person.At}|{string.Join(',', person.Skills)}|{session.State.Cult.Stage}|{actions}|{(unlocks.Has(Feature.Ranks) && person.IsFollower ? arts.PromoteRefusal(person) : null)}|{(person.IsFollower ? daily.Spirits().Change : 0)}|{string.Join(',', circles.Of(person).Select(other => $"{other.Id}{other.Known}{other.IsFollower}{other.JailedUntil > session.State.Minutes}"))}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        if (attention.Person < 0)
        {
            return;
        }

        Person person = session.State.People[attention.Person];
        // A question left hanging about somebody else is forgotten.
        doubted = doubted == person.Id ? doubted : -1;
        HBoxContainer header = into.Row(10);
        header.AddChild(UiExtensions.Picture(livery.Likeness(person.Look), new Vector2(48, 80)));
        VBoxContainer name = header.Column(2);
        name.Heading(person.Name);
        name.Text(person.IsProphet ? $"Voice of {session.State.Identity.Name}" : person.Rank == Rank.Follower ? person.Title : $"{person.Title}, {(person.Rank == Rank.Acolyte ? "Acolyte" : "High Priest")}", "Faint");
        name.Text(person.Gone ? "Given to the dark" : person.Status(session.State.Minutes), "Faint");
        if (person.Gone)
        {
            return;
        }

        if (person.IsProphet)
        {
            into.Card().Text("This is you. Right-click in town to walk somewhere.", "Faint");
        }
        else if (person.IsFollower)
        {
            Faithful(into, person);
        }
        else
        {
            Prospect(into, person);
        }

        if (unlocks.Has(Feature.Skills))
        {
            Talents(into, person);
        }

        // Who knows whom only matters once somebody can vouch.
        if (!person.IsProphet && (person.Known || person.IsFollower) && flock.Count > 0)
        {
            Circle(into, person);
        }

        into.Action("Follow with camera", () => attention.Watch(person.Id));
    }

    private void Prospect(VBoxContainer into, Person person)
    {
        VBoxContainer card = into.Card();
        if (!person.Known)
        {
            card.Text("A stranger. Talk to them to learn who they are and what they need.", "Faint");
        }
        else
        {
            card.Text($"{person.Mind}.", "Heading");
            card.Text($"{person.Importance}. Lives at {headquarters.NameOf(session.Town.Sites[person.Home])}.", "Faint");
            card.Text($"Trust {(int)person.Confidence}%{(unlocks.Has(Feature.Faithful) ? $" (a rite needs {recruiting.Trust}%)" : string.Empty)}", "Faint");
            card.AddChild(new ProgressBar { Value = person.Confidence, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) });
            if (unlocks.Has(Feature.Faithful) && (person.Brainwash > 0 || person.Confidence >= recruiting.Trust))
            {
                card.Text($"Brainwashed {(int)person.Brainwash}% (joins at 100%)", "Faint");
                card.AddChild(new ProgressBar { Value = person.Brainwash, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) });
            }

            if (recruiting.Reluctance(person) is string reluctance)
            {
                card.Text(reluctance, "Faint").AddThemeColorOverride("font_color", Palette.Bad);
            }

            if (needs.Read(person) is Lack lack)
            {
                card.Text($"{lack.Story} {lack.Help}", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
            }

            Standing(card, person);
        }

        foreach (MissionKind kind in Offered(person))
        {
            MissionDefinition mission = catalog.Get(kind);
            int cost = board.Cost(kind);
            string? refusal = board.OrderRefusal(kind, -1, person.Id);
            int volunteer = board.Volunteer(kind);
            string who = volunteer > 0 ? $" {session.State.People[volunteer].Name} will see to it." : string.Empty;
            Button button = into.Action(cost > 0 ? $"{mission.Name} (${cost})" : mission.Name, () => board.Order(kind, -1, person.Id), refusal, mission.Description + who);
            // The one approach they need stands out from the rest.
            if (person.Known && needs.Meets(person, kind))
            {
                button.ThemeTypeVariation = "Chosen";
            }

            if (refusal is not null)
            {
                into.Text(refusal, "Faint");
            }
        }
    }

    private void Faithful(VBoxContainer into, Person person)
    {
        VBoxContainer card = into.Card();
        Loyalty(card, person);
        card.Text($"{person.Importance}. Lives at {headquarters.NameOf(session.Town.Sites[person.Home])}.", "Faint");
        Standing(card, person);
        if (unlocks.Has(Feature.Ranks) && person.Rank != Rank.HighPriest)
        {
            Rank rank = person.Rank + 1;
            (int money, int essence) = arts.Cost(rank);
            string title = rank == Rank.Acolyte ? "Acolyte" : "High Priest";
            string? refusal = arts.PromoteRefusal(person);
            into.Action($"Raise to {title} (${money}, {essence} essence)", () => arts.Promote(person), refusal, rank > person.Rewarded ? "Every talent grows by 2, and they fight and lead far better." : "They kept the talents of this rank, and will fight and lead far better again.");
            if (refusal is not null)
            {
                into.Text(refusal, "Faint");
            }
        }

        Duty(into, person);

        if (flock.Free(person))
        {
            CastOut(into, person);
        }
    }

    // One click too many would lose a business or a rank that took days to win.
    private void CastOut(VBoxContainer into, Person person)
    {
        if (doubted != person.Id)
        {
            into.Action("Cast out", () => doubted = person.Id, tooltip: "Frees a place under your roof.");
            return;
        }

        VBoxContainer card = into.Card();
        string holding = person.Owns >= 0 ? $" {headquarters.NameOf(session.Town.Sites[person.Owns])} goes with them." : string.Empty;
        card.Text($"Cast {person.Name} out?{holding}", "Faint").AddThemeColorOverride("font_color", Palette.Bad);
        card.Action("Yes, cast them out", () =>
        {
            doubted = -1;
            flock.Lose(person, $"{person.Name} was cast out.");
        });
        card.Action("Keep them", () => doubted = -1);
    }

    private void Duty(VBoxContainer into, Person person)
    {
        if (duties.Offered.Count == 0)
        {
            return;
        }

        VBoxContainer card = into.Card();
        card.Text(person.Duty is MissionKind held ? $"Standing duty: {catalog.Get(held).Name}" : "No standing duty");
        card.Text(duties.Waiting(person) ?? "Done each day without being asked. It teaches nothing and stirs no loyalty.", "Faint");
        GridContainer choices = new() { Columns = 2 };
        card.AddChild(choices);
        foreach (MissionKind? kind in duties.Offered.Select(kind => (MissionKind?)kind).Prepend(null))
        {
            MissionKind? choice = kind;
            Button button = choices.Action(choice is MissionKind named ? catalog.Get(named).Name : "None", () => duties.Assign(person, choice), tooltip: choice is MissionKind told ? catalog.Get(told).Description : "Wait to be asked.");
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.Modulate = person.Duty == choice ? new Color(1.25f, 1.15f, 0.8f) : Colors.White;
        }

        if (Errand(person) is Mission errand)
        {
            card.Action("Call back", () => board.Recall(errand), tooltip: "They stay within reach for a few hours.");
        }
    }

    private Mission? Errand(Person person)
        => session.State.Missions.FirstOrDefault(mission => mission.Id == person.Mission && mission.Standing);

    private void Loyalty(VBoxContainer card, Person person)
    {
        bool nightly = unlocks.Has(Feature.Journal);
        double change = daily.Spirits().Change;
        string tonight = nightly ? $" ({change:+0;-0;0} at midnight)" : string.Empty;
        bool leaving = nightly && person.Loyalty + change < daily.Breaking;
        bool shaky = leaving || person.Loyalty < flock.Shaky;
        Label label = card.Text($"Loyalty {(int)person.Loyalty}%{tonight}", shaky ? "Heading" : string.Empty);
        if (!shaky)
        {
            return;
        }

        label.AddThemeColorOverride("font_color", Palette.Bad);
        if (leaving)
        {
            card.Text("They will leave tonight unless something changes.", "Faint").AddThemeColorOverride("font_color", Palette.Bad);
        }

        card.Text($"{(leaving ? string.Empty : "Wavering. ")}{ledger.Mending}", "Faint");
    }

    private void Circle(VBoxContainer into, Person person)
    {
        IReadOnlyList<Person> circle = circles.Of(person);
        if (circle.Count == 0)
        {
            return;
        }

        VBoxContainer card = into.Card();
        card.Text("Their circle");
        if (!person.IsFollower)
        {
            int vouchers = circles.Vouchers(person).Count;
            string effect = vouchers > 0
                ? $"{vouchers} of yours {(vouchers == 1 ? "vouches" : "vouch")} for you: trust and rites go {(circles.Sway(person) - 1) * 100:0}% further."
                : circle.Any(other => other.IsFollower) ? "Yours who are close to them are in jail and cannot speak for you."
                : "Win somebody close to them and your word will carry further.";
            card.Text(effect, "Faint").AddThemeColorOverride("font_color", vouchers > 0 ? Palette.Good : Palette.Bone);
        }

        List<Person> met = [.. circle.Where(other => other.Known || other.IsFollower).OrderByDescending(other => other.IsFollower).Take(listed)];
        foreach (Person other in met)
        {
            int id = other.Id;
            string faith = other.IsFollower ? ", faithful" : string.Empty;
            card.Action($"{other.Name}{faith}", () => attention.PickPerson(id), tooltip: $"{other.Title}, {circles.Tie(person, other)}.");
        }

        int strangers = circle.Count(other => !other.Known && !other.IsFollower);
        int unlisted = circle.Count - strangers - met.Count;
        if (unlisted > 0)
        {
            card.Text($"And {unlisted} more you know.", "Faint");
        }

        if (strangers > 0)
        {
            card.Text($"{strangers} {(strangers == 1 ? "other is a stranger" : "others are strangers")} to you.", "Faint");
        }
    }

    private void Standing(VBoxContainer card, Person person)
    {
        if (person.Owns < 0)
        {
            return;
        }

        Site place = session.Town.Sites[person.Owns];
        card.Text($"Runs {place.Name}.", "Faint");
        if (unlocks.Has(Feature.Town))
        {
            string gift = holdings.Gift(place.Kind) is string words ? $" {words}" : string.Empty;
            string income = place.Type.Income > 0 ? $": ${place.Type.Income} a day" : string.Empty;
            card.Text($"{(person.IsFollower ? "Yours" : "Convert them and it is yours")}{income}.{gift}", "Faint");
        }
    }

    private void Talents(VBoxContainer into, Person person)
    {
        GridContainer skills = new() { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        into.Card().AddChild(skills);
        foreach (Skill skill in Enum.GetValues<Skill>())
        {
            Icon icon = (Icon)((int)Icon.Charm + (int)skill);
            HBoxContainer entry = skills.Row();
            entry.AddChild(UiExtensions.Picture(shelf.Icon(icon), new Vector2(22, 22)));
            entry.Tag($"{skill} {person.Level(skill)}");
        }
    }

    // Only what the cult has learned to do, and only what makes sense with somebody at this point.
    private IEnumerable<MissionKind> Offered(Person person)
        => person.IsProphet || person.IsFollower || person.Gone
            ? []
            : approaches.Where(kind => catalog.Get(kind).Stage <= session.State.Cult.Stage && (kind == MissionKind.Talk) != person.Known);
}
