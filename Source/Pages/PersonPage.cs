namespace Markwardt.CultManager;

/// <summary>
/// The page about one person: what is known of them and what can be done with them.
/// </summary>
internal interface IPersonPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class PersonPage(IGameSession session, IAttention attention, IDutyCatalog catalog, IFlock flock, IRecruiting recruiting, IDarkArts arts, IHoldings holdings, IUnlocks unlocks, IHeadquarters headquarters, IShelf shelf, ILivery livery, IDuties duties, IDutyRules rules, IDailyRound daily, ILedger ledger, INeeds needs, ITimetable timetable, ICourtship courtship) : IPersonPage
{
    private readonly ulong settling = 500;
    private int doubted = -1;
    private ulong doubtedAt;
    private int chosen = -1;
    private int chosenFor = -1;
    private GameState? asked;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Person;

    /// <inheritdoc />
    public string Signature()
    {
        // A question left open in another game is not carried into this one.
        if (asked != session.State)
        {
            doubted = -1;
            chosen = -1;
            chosenFor = -1;
            asked = session.State;
        }

        if (attention.Person < 0)
        {
            return "none";
        }

        Person person = session.State.People[attention.Person];
        string actions = string.Join(',', Ways(person).Select(way => $"{way.Name}{way.Refusal ?? "ok"}{way.Worker?.Id}"));
        string duty = person.IsFollower || person.IsProphet
            ? $"{duties.Words(person)}{duties.Waiting(person)}{flock.Free(person)}{string.Join(',', duties.Offered.Select(kind => duties.Refusal(person, kind)))}"
            : duties.Worker(person.Id) is Person worker ? $"{worker.Id}{duties.Words(worker)}{duties.Waiting(worker)}" : string.Empty;
        string status = person.Status(session.State.Minutes, duties.Words(person));
        string looks = $"{string.Join(',', Looks(person).Select(look => $"{look.Place}{look.Refusal ?? "ok"}{look.Worker?.Id}"))}{string.Join(',', Looking(person).Select(by => $"{by.Id}{duties.Words(by)}"))}";
        string rounds = $"{courtship.Words(person)}{courtship.RoundsRefusal(person)}{courtship.Listed.Count}{courtship.Listed.ToList().IndexOf(person)}";
        return $"{rounds}|{looks}|{timetable.Occupied(person, session.State.Minutes)}|{flock.Count > 0}|{duty}|{doubted}|{chosen}|{person.Id}|{person.Known}|{(int)person.Confidence}|{(int)person.Brainwash}|{person.IsFollower}|{person.Gone}|{(int)person.Loyalty}|{person.Rank}|{status}|{person.At}|{string.Join(',', person.Skills)}|{session.State.Cult.ReputationLevel}|{actions}|{(unlocks.Has(Feature.Ranks) && person.IsFollower ? arts.PromoteRefusal(person) : null)}|{(person.IsFollower ? daily.Spirits().Change : 0)}";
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
        name.Text(person.Gone ? "Given to the dark" : person.Status(session.State.Minutes, duties.Words(person)), "Faint");
        if (person.Gone)
        {
            return;
        }

        if (!person.IsProphet && (person.Known || person.IsFollower))
        {
            Days(into, person);
        }

        if (person.IsProphet)
        {
            into.Card().Text("This is you. Right-click in town to walk somewhere, which stops whatever you were at.", "Faint");
            Duty(into, person);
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

        into.Action("Follow with camera", () => attention.Watch(person.Id));
    }

    // When and where their days are spoken for, which is when they cannot be asked anywhere.
    private void Days(VBoxContainer into, Person person)
    {
        VBoxContainer card = into.Card();
        string place = person.Work >= 0 ? $"{headquarters.NameOf(session.Town.Sites[person.Work])}. " : string.Empty;
        card.Text($"{place}{timetable.Hours(person)}", "Faint");
        if (!person.IsFollower && timetable.Occupied(person, session.State.Minutes) is string busy)
        {
            card.Text(busy, "Faint").AddThemeColorOverride("font_color", Palette.Gold);
        }
    }

    private void Prospect(VBoxContainer into, Person person)
    {
        if (!person.Known)
        {
            Stranger(into, person);
            return;
        }

        VBoxContainer card = into.Card();
        card.Text($"{person.Mind}.", "Heading");
        card.Text($"{person.Importance}. Lives at {headquarters.NameOf(session.Town.Sites[person.Home])}.", "Faint");
        card.Text($"Trust {(int)person.Confidence}%{(unlocks.Has(Feature.Faithful) ? $" (rites need {recruiting.Trust}%)" : string.Empty)}", "Faint");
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

        // Past complete trust only the rites are left, and treats are not worth pointing to.
        if (needs.Read(person) is Lack lack && (person.Confidence < recruiting.Trust || needs.Of(person) == Need.Meaning))
        {
            card.Text($"{lack.Story} {lack.Help}", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
        }

        Standing(card, person);
        Winning(into, person);
        if (unlocks.Has(Feature.Faithful))
        {
            Listing(into, person);
        }
    }

    // Nothing can be said to a stranger: first they are found out about, where they live or work.
    private void Stranger(VBoxContainer into, Person person)
    {
        VBoxContainer card = into.Card();
        card.Text("A stranger. Until you know something about them there is nothing to say to them.", "Faint");
        DutyDefinition way = Investigation(person);
        if (way.ReputationLevel > session.State.Cult.ReputationLevel)
        {
            card.Text($"Somebody of their standing is only found out by \"{way.Name}\", from reputation level {way.ReputationLevel}.", "Faint").AddThemeColorOverride("font_color", Palette.Bad);
            return;
        }

        card.Text($"\"{way.Name}\" can find them out. It learns of the most important there first.", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
        foreach (Person by in Looking(person))
        {
            card.Text($"{(by.IsProphet ? "You" : by.Name)}: {duties.Words(by)}");
            card.Action($"Stop {(by.IsProphet ? "yourself" : by.Name)}", () => duties.Stop(by), tooltip: by.Stopping).ClipText = true;
        }

        HashSet<string> said = [];
        foreach ((int place, string name, Person? worker, string? refusal) in Looks(person))
        {
            string sent = worker is { IsProphet: false } ? $" {worker.Name} will see to it." : worker?.Doing is not null ? " You will leave what you are doing." : string.Empty;
            into.Action(name, () =>
            {
                if (worker is not null)
                {
                    duties.Assign(worker, way.Kind, post: place);
                }
            }, refusal, $"{way.Description} {rules.Rate(way.Kind, worker)}{sent}").ClipText = true;
            if (refusal is not null && said.Add(refusal))
            {
                into.Text(refusal, "Faint");
            }
        }
    }

    // The least that will reach somebody of their standing.
    private DutyDefinition Investigation(Person person)
        => catalog.All.Where(duty => duty.Uncovers >= person.Tier).MinBy(duty => duty.Uncovers)!;

    private IEnumerable<(int Place, string Name, Person? Worker, string? Refusal)> Looks(Person person)
    {
        if (person.Known || person.IsProphet || person.IsFollower || person.Gone || Investigation(person) is not DutyDefinition way || way.ReputationLevel > session.State.Cult.ReputationLevel)
        {
            yield break;
        }

        foreach (int place in new[] { person.Home, person.Work }.Where(site => site >= 0).Distinct())
        {
            Person? worker = duties.Best(way.Kind);
            string? refusal = rules.Barren(way.Kind, place)
                ?? (worker is null ? duties.Refusal(session.State.Prophet, way.Kind) ?? "Nobody can take this." : rules.Short(way.Kind));
            yield return (place, $"{way.Name}: {headquarters.NameOf(session.Town.Sites[place])}", worker, refusal);
        }
    }

    // Whoever has been sent to look where this stranger lives or works.
    private IEnumerable<Person> Looking(Person person)
        => person.Known
            ? []
            : session.State.People.Where(by => by.Doing is DutyKind kind && catalog.Get(kind).Uncovers >= person.Tier && by.Post >= 0 && (by.Post == person.Home || by.Post == person.Work));

    private void Listing(VBoxContainer into, Person person)
    {
        int place = courtship.Listed.ToList().IndexOf(person);
        if (place >= 0)
        {
            into.Action($"Take off your list (now number {place + 1})", () => courtship.Remove(person)).ClipText = true;
        }
        else
        {
            into.Action("Add to your list", () => courtship.Add(person), courtship.Refusal(person), "The list is worked down one after another, from talk to joining: see Prospects.");
        }
    }

    // Offered to whoever is fit to win people over, once there is a list or they are on their rounds.
    private void Rounds(VBoxContainer card, Person person)
    {
        if (courtship.Words(person) is string words)
        {
            card.Text(words, "Faint").AddThemeColorOverride("font_color", Palette.Gold);
            card.Action(person.IsProphet ? "Leave your list" : "Stop working the list", () => courtship.End(person), tooltip: "Whatever is under way is finished first.");
        }
        else if (courtship.Listed.Count > 0 && rules.Trusted(person))
        {
            card.Action($"Work down your list ({courtship.Listed.Count})", () => courtship.Begin(person), courtship.RoundsRefusal(person), "One after another, from talk to joining.").ClipText = true;
        }
    }

    private void Winning(VBoxContainer into, Person person)
    {
        VBoxContainer card = into.Card();
        Person? worker = duties.Worker(person.Id);
        if (worker is not null)
        {
            card.Text($"{(worker.IsProphet ? "You" : worker.Name)}: {duties.Words(worker)}");
            card.Text(duties.Waiting(worker) ?? "Keeps at it until it can go no further, or you call it off.", "Faint");
            card.Action("Stop", () => duties.Stop(worker), tooltip: worker.Stopping);
        }
        else
        {
            card.Text("Choose how to win them over. It carries on by itself.", "Faint");
        }

        // Only once there is a choice of who to send is it worth offering.
        if (session.State.Followers.Any(rules.Trusted))
        {
            string who = chosenFor == person.Id && chosen >= 0 ? Name(session.State.People[chosen]) : worker is not null ? Name(worker) : "whoever is best placed";
            card.Action($"Who: {who}", () => Cycle(person), tooltip: "Click to choose who sees to it.").ClipText = true;
        }

        HashSet<string> said = [];
        foreach ((DutyKind kind, Approach approach, string name, string description, Person? by, string? refusal) in Ways(person))
        {
            string sent = by is { IsProphet: false } ? $" {by.Name} will see to it." : by?.Doing is not null && by.Subject != person.Id ? " You will leave what you are doing." : string.Empty;
            Button button = into.Action(name, () =>
            {
                if (by is not null)
                {
                    duties.Assign(by, kind, person.Id, approach);
                }
            }, refusal, description + sent);
            // The one approach they need stands out from the rest.
            if (refusal is null && (kind == DutyKind.Rite ? needs.Of(person) == Need.Meaning : needs.Meets(person, approach)))
            {
                button.ThemeTypeVariation = "Chosen";
            }

            if (worker is not null && worker.Doing == kind && (kind == DutyKind.Rite || worker.Approach == approach))
            {
                button.Modulate = new Color(1.25f, 1.15f, 0.8f);
            }

            if (refusal is not null && said.Add(refusal))
            {
                into.Text(refusal, "Faint");
            }
        }
    }

    private string Name(Person person)
        => person.IsProphet ? "you" : person.Name;

    private void Cycle(Person subject)
    {
        List<int> ids = [-1, .. session.State.People.Where(person => person.IsProphet || (person.IsFollower && rules.Trusted(person))).OrderByDescending(person => person.IsProphet).ThenByDescending(person => person.Doing is null).Select(person => person.Id)];
        int at = chosenFor == subject.Id ? ids.IndexOf(chosen) : 0;
        chosen = ids[(at + 1) % ids.Count];
        chosenFor = subject.Id;
    }

    // Only what the cult has learned to do, each with who would do it and why they could not.
    private IEnumerable<(DutyKind Kind, Approach Approach, string Name, string Description, Person? Worker, string? Refusal)> Ways(Person person)
    {
        if (!person.Known || person.IsProphet || person.IsFollower || person.Gone)
        {
            yield break;
        }

        foreach (ApproachDefinition way in duties.Approaches)
        {
            double price = rules.Price(way.Approach);
            string name = price > 0 ? $"{way.Name} (${price:0} an hour)" : way.Name;
            Person worker = Sent(person, DutyKind.Befriend, way.Approach);
            yield return (DutyKind.Befriend, way.Approach, name, way.Description, worker, duties.Refusal(worker, DutyKind.Befriend, person.Id, way.Approach) ?? Unpaid(person, DutyKind.Befriend, way.Approach));
        }

        DutyDefinition rite = catalog.Get(DutyKind.Rite);
        if (rite.ReputationLevel <= session.State.Cult.ReputationLevel)
        {
            Person leader = Sent(person, DutyKind.Rite, Approach.Talk);
            yield return (DutyKind.Rite, Approach.Talk, $"{rite.Name} (${rite.Uses[Goods.Money]:0} an hour)", rite.Description, leader, duties.Refusal(leader, DutyKind.Rite, person.Id) ?? Unpaid(person, DutyKind.Rite, Approach.Talk));
        }
    }

    // What is under way already may wait for its money; nothing else is dropped for what cannot be paid for.
    private string? Unpaid(Person subject, DutyKind kind, Approach approach)
        => duties.Worker(subject.Id) is Person worker && worker.Doing == kind && (kind == DutyKind.Rite || worker.Approach == approach) ? null : rules.Short(kind, approach);

    // Whoever was picked by hand, else whoever is at it already, else whoever is best placed.
    private Person Sent(Person subject, DutyKind kind, Approach approach)
        => chosenFor == subject.Id && chosen >= 0 && (session.State.People[chosen] is { IsProphet: true } or { IsFollower: true }) && rules.Trusted(session.State.People[chosen])
            ? session.State.People[chosen]
            : duties.Worker(subject.Id) is Person worker && duties.Refusal(worker, kind, subject.Id, approach) is null
                ? worker
                : duties.Best(kind, subject.Id, approach) ?? duties.Worker(subject.Id) ?? session.State.Prophet;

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
            string gains = rank > person.Rewarded ? "Every talent grows by 2, they fight and lead far better, and can win people over as you do." : "They kept the talents of this rank, and will fight, lead and win people over again.";
            string gathers = rank == Rank.HighPriest ? " A High Priest also gathers 4 essence each night." : string.Empty;
            into.Action($"Raise to {title} ({money.Dollars}, {essence} essence)", () => arts.Promote(person), refusal, gains + gathers);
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
        else
        {
            into.Action("Cast out", () => { }, "Not while they are away, held or laid up.");
        }
    }

    // One click too many would lose a business or a rank that took days to win.
    private void CastOut(VBoxContainer into, Person person)
    {
        if (doubted != person.Id)
        {
            into.Action("Cast out", () => (doubted, doubtedAt) = (person.Id, Time.GetTicksMsec()), tooltip: "Frees a place under your roof.");
            return;
        }

        VBoxContainer card = into.Card();
        string holding = person.Owns >= 0 ? $" {headquarters.NameOf(session.Town.Sites[person.Owns])} goes with them." : string.Empty;
        card.Text($"Cast {person.Name} out?{holding}", "Faint").AddThemeColorOverride("font_color", Palette.Bad);
        card.Action("Keep them", () => doubted = -1);
        card.Action("Yes, cast them out", () =>
        {
            // The page scrolls to the question, which can bring this under the second press of a double click.
            if (Time.GetTicksMsec() - doubtedAt < settling)
            {
                return;
            }

            doubted = -1;
            flock.Lose(person, $"{person.Name} was cast out.");
        });
        // The question is asked at the foot of a long page, and must not open out of sight.
        card.AddToGroup(ISidePage.Reveal);
    }

    private void Duty(VBoxContainer into, Person person)
    {
        if (duties.Offered.Count == 0)
        {
            return;
        }

        VBoxContainer card = into.Card();
        card.Text(duties.Words(person) is string words ? $"Duty: {words}" : "No duty");
        string about = person.Doing is DutyKind held
            ? duties.Waiting(person) ?? rules.Rate(held, person)
            : "Whatever you choose is kept up until you say otherwise.";
        if (about.Length > 0)
        {
            card.Text(about, "Faint");
        }
        if (person.Doing is DutyKind kind && catalog.Get(kind).ForPerson)
        {
            int subject = person.Subject;
            card.Action("Find them", () =>
            {
                attention.PickPerson(subject);
                attention.Watch(subject);
            });
        }

        Rounds(card, person);

        GridContainer choices = new() { Columns = 2 };
        card.AddChild(choices);
        foreach (DutyKind? offered in duties.Offered.Select(offered => (DutyKind?)offered).Prepend(null))
        {
            DutyKind? choice = offered;
            Button button = choices.Action(choice is DutyKind named ? catalog.Get(named).Name : "None", () =>
            {
                if (choice is DutyKind taken)
                {
                    duties.Assign(person, taken);
                }
                else
                {
                    duties.Stop(person);
                }
            }, choice is DutyKind asked ? duties.Refusal(person, asked) : null, choice is DutyKind told ? $"{catalog.Get(told).Description} {rules.Rate(told, person)}" : person.Rounds ? person.Stopping : "Wait to be asked.");
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ClipText = true;
            button.Modulate = person.Doing == choice ? new Color(1.25f, 1.15f, 0.8f) : Colors.White;
        }
    }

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
}
