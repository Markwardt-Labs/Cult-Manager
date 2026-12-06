namespace Markwardt.CultManager;

/// <summary>
/// The page about one person: what is known of them and what can be done with them.
/// </summary>
internal interface IPersonPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class PersonPage(IGameSession session, IAttention attention, IDutyCatalog catalog, IFlock flock, IRecruiting recruiting, IDarkArts arts, IHoldings holdings, IUnlocks unlocks, IHeadquarters headquarters, IShelf shelf, ILivery livery, IWardrobe wardrobe, IDuties duties, IDutyRules rules, IDailyRound daily, ILedger ledger, INeeds needs, ITimetable timetable, ICourtship courtship) : IPersonPage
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
    public string Title => attention.Person < 0 ? string.Empty : session.State.People[attention.Person].Name;

    /// <inheritdoc />
    public string About => attention.Person >= 0 && session.State.People[attention.Person].IsProphet ? "This is you. Right-click in town to walk somewhere, which stops whatever you were at." : string.Empty;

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
            ? $"{duties.Words(person)}{duties.Waiting(person)}{duties.Resting(person)}{flock.Free(person)}{string.Join(',', duties.Offered.Select(kind => duties.Refusal(person, kind)))}"
            : duties.Worker(person.Id) is Person worker ? $"{worker.Id}{duties.Words(worker)}{duties.Waiting(worker)}{duties.Resting(worker)}" : string.Empty;
        string status = person.Status(session.State.Minutes, duties.Words(person));
        string looks = $"{string.Join(',', Looks(person).Select(look => $"{look.Place}{look.Refusal ?? "ok"}{look.Worker?.Id}"))}{string.Join(',', Looking(person).Select(by => $"{by.Id}{duties.Words(by)}"))}";
        string rounds = $"{courtship.Words(person)}{courtship.RoundsRefusal(person)}{courtship.Listed.Count}{courtship.Listed.ToList().IndexOf(person)}";
        return $"{courtship.Open}|{rounds}|{looks}|{flock.Count > 0}|{duty}|{doubted}|{chosen}|{person.Id}|{person.Known}|{(int)person.Confidence}|{(int)person.Brainwash}|{person.IsFollower}|{person.Gone}|{(int)person.Loyalty}|{person.Rank}|{status}|{person.At}|{string.Join(',', person.Skills)}|{session.State.Cult.ReputationLevel}|{actions}|{(unlocks.Has(Feature.Ranks) && person.IsFollower ? arts.PromoteRefusal(person) : null)}|{(person.IsFollower ? daily.Spirits().Change : 0)}";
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
        HBoxContainer header = into.Row(8);
        header.AddChild(UiExtensions.Picture(livery.Likeness(wardrobe.Portrait(person)), new Vector2(36, 60)));
        VBoxContainer facts = header.Column(1);
        HBoxContainer top = facts.Row();
        top.Line(person.IsProphet ? $"Voice of {session.State.Identity.Name}" : person.Rank == Rank.Follower ? person.Title : $"{person.Title}, {(person.Rank == Rank.Acolyte ? "Acolyte" : "High Priest")}");
        if (!person.Gone)
        {
            top.Small("Follow", () => attention.Watch(person.Id), tooltip: "Follow with the camera.");
        }

        facts.Note(person.Gone ? "Given to the dark" : person.Status(session.State.Minutes, duties.Words(person)), Palette.Bone);
        if (person.Gone)
        {
            return;
        }

        // Where their days are spent, which says where they can be found.
        if (!person.IsProphet && (person.Known || person.IsFollower))
        {
            string place = person.Work >= 0 ? $"{headquarters.NameOf(session.Town.Sites[person.Work])}. " : string.Empty;
            facts.Note($"{place}{timetable.Hours(person)}");
        }

        if (unlocks.Has(Feature.Skills))
        {
            Talents(into, person);
        }

        if (person.IsProphet)
        {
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
    }

    private void Prospect(VBoxContainer into, Person person)
    {
        if (!person.Known)
        {
            Stranger(into, person);
            return;
        }

        VBoxContainer card = into.Card();
        card.Section($"{person.Mind}.");
        card.Note($"{person.Importance}. {Living(person)}");
        (ProgressBar trust, Label _) = card.Meter(person.Confidence, $"Trust {(int)person.Confidence}%");
        if (unlocks.Has(Feature.Faithful))
        {
            trust.Explain($"Rites need {recruiting.Trust}%. Left alone for a night, it falls by {recruiting.Cooling} unless it is complete.");
        }

        if (unlocks.Has(Feature.Faithful) && (person.Brainwash > 0 || person.Confidence >= recruiting.Trust))
        {
            card.Meter(person.Brainwash, $"Brainwashed {(int)person.Brainwash}%").Bar.Explain($"They join at 100%. Left alone for a night, it falls by {recruiting.Fading}.");
        }

        if (recruiting.Reluctance(person) is string reluctance)
        {
            card.Text(reluctance, "Faint").AddThemeColorOverride("font_color", Palette.Bad);
        }

        // Past complete trust only the rites are left, and treats are not worth pointing to.
        if (needs.Read(person) is Lack lack && (person.Confidence < recruiting.Trust || needs.Of(person) == Need.Meaning))
        {
            card.Note(lack.Short, Palette.Gold).Explain($"{lack.Story} {lack.Help}");
        }

        Standing(card, person);
        Winning(into, person);
        if (courtship.Open)
        {
            Listing(into, person);
        }
    }

    // Nothing can be said to a stranger: first they are found out about, where they live or work.
    private void Stranger(VBoxContainer into, Person person)
    {
        VBoxContainer card = into.Card();
        DutyDefinition way = Investigation(person);
        card.Section("A stranger").Explain($"Until you know something about them there is nothing to say to them. \"{way.Name}\" finds them out, learning of the most important there first.");
        if (way.ReputationLevel > session.State.Cult.ReputationLevel)
        {
            card.Note($"Needs \"{way.Name}\", from level {way.ReputationLevel}", Palette.Bad);
            return;
        }

        foreach (Person by in Looking(person))
        {
            card.Text($"{(by.IsProphet ? "You" : by.Name)}: {duties.Words(by)}");
            card.Small($"Stop {(by.IsProphet ? "yourself" : by.Name)}", () => duties.Stop(by), tooltip: by.Stopping).ClipText = true;
        }

        foreach ((int place, string name, Person? worker, string? refusal) in Looks(person))
        {
            string sent = worker is { IsProphet: false } ? $" {worker.Name} will see to it." : worker?.Doing is not null ? " You will leave what you are doing." : string.Empty;
            into.Small(name, () =>
            {
                if (worker is not null)
                {
                    duties.Assign(worker, way.Kind, post: place);
                }
            }, refusal, $"{way.Description} {rules.Rate(way.Kind, worker)}{sent}").ClipText = true;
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
            into.Small($"Unlist (number {place + 1})", () => courtship.Remove(person), tooltip: "Take them off the list.").ClipText = true;
            HBoxContainer order = into.Row();
            order.Small("Sooner", () => courtship.Move(person, -1), place == 0 ? "Already first." : null, "See to them sooner.");
            order.Small("Later", () => courtship.Move(person, 1), place == courtship.Listed.Count - 1 ? "Already last." : null, "See to them later.");
        }
        else
        {
            into.Small("Add to the list", () => courtship.Add(person), courtship.Refusal(person), "Acolytes work down it one after another, from talk to joining: see Prospects.");
        }
    }

    // Offered to followers fit to win people over, once there is a list or they are on their rounds.
    private void Rounds(VBoxContainer card, Person person)
    {
        if (courtship.Words(person) is string words)
        {
            card.Text(words, "Faint").AddThemeColorOverride("font_color", Palette.Gold);
            card.Small("Stop working the list", () => courtship.End(person), tooltip: "Whatever is under way is finished first.");
        }
        else if (person.IsFollower && courtship.Listed.Count > 0 && rules.Trusted(person))
        {
            card.Small($"Work down the list ({courtship.Listed.Count})", () => courtship.Begin(person), courtship.RoundsRefusal(person), "One after another, from talk to joining. Between visits they go on with what they were doing, or beg.").ClipText = true;
        }
    }

    private void Winning(VBoxContainer into, Person person)
    {
        VBoxContainer card = into.Card();
        Person? worker = duties.Worker(person.Id);
        HBoxContainer header = card.Row();
        header.Line("Win them over", "Section").Explain("Choose how. It carries on by itself until it can go no further, or you call it off.");
        // Only once there is a choice of who to send is it worth offering.
        if (session.State.Followers.Any(rules.Trusted))
        {
            string who = chosenFor == person.Id && chosen >= 0 ? Name(session.State.People[chosen]) : worker is not null ? Name(worker) : "best placed";
            header.Small($"Who: {who}", () => Cycle(person), tooltip: "Click to choose who sees to it.");
        }

        if (worker is not null)
        {
            HBoxContainer under = card.Row();
            under.Line($"{(worker.IsProphet ? "You" : worker.Name)}: {duties.Words(worker)}", "Value").Explain($"{(worker.IsProphet ? "You" : worker.Name)}: {duties.Words(worker)}");
            under.Small("Stop", () => duties.Stop(worker), tooltip: worker.Stopping);
            if ((duties.Waiting(worker) ?? duties.Resting(worker)) is string waiting)
            {
                card.Note(waiting, Palette.Gold);
            }
        }

        GridContainer ways = card.Grid(2);
        foreach ((DutyKind kind, Approach approach, string name, string description, Person? by, string? refusal) in Ways(person))
        {
            string sent = by is { IsProphet: false } ? $" {by.Name} will see to it." : by?.Doing is not null && by.Subject != person.Id ? " You will leave what you are doing." : string.Empty;
            Button button = ways.Small(name, () =>
            {
                if (by is not null)
                {
                    duties.Assign(by, kind, person.Id, approach);
                }
            }, refusal, description + sent);
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ClipText = true;
            // The one approach they need stands out from the rest.
            if (refusal is null && (kind == DutyKind.Rite ? needs.Of(person) == Need.Meaning : needs.Meets(person, approach)))
            {
                button.ThemeTypeVariation = "SmallChosen";
            }

            if (worker is not null && worker.Doing == kind && (kind == DutyKind.Rite || worker.Approach == approach))
            {
                button.Modulate = new Color(1.25f, 1.15f, 0.8f);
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
            double price = rules.Price(way.Approach) * rules.Pace;
            string name = price > 0 ? $"{way.Name}  {new RateFigure { Icon = Icon.Funds, Amount = -price }.Text}" : way.Name;
            Person worker = Sent(person, DutyKind.Befriend, way.Approach);
            yield return (DutyKind.Befriend, way.Approach, name, way.Description, worker, duties.Refusal(worker, DutyKind.Befriend, person.Id, way.Approach) ?? Unpaid(person, DutyKind.Befriend, way.Approach));
        }

        DutyDefinition rite = catalog.Get(DutyKind.Rite);
        if (rite.ReputationLevel <= session.State.Cult.ReputationLevel)
        {
            Person leader = Sent(person, DutyKind.Rite, Approach.Talk);
            yield return (DutyKind.Rite, Approach.Talk, $"{rite.Name}  {new RateFigure { Icon = Icon.Funds, Amount = -rite.Uses[Goods.Funds] * rules.Pace }.Text}", rite.Description, leader, duties.Refusal(leader, DutyKind.Rite, person.Id) ?? Unpaid(person, DutyKind.Rite, Approach.Talk));
        }
    }

    // Preaching of a kind uses and brings nothing that could be counted, and would otherwise say nothing.
    private string Noticed(DutyKind kind)
        => catalog.Get(kind).Hearers > 0 ? "gets the cult noticed" : string.Empty;

    // What is under way already may wait to be paid for; nothing else is dropped for what cannot be.
    private string? Unpaid(Person subject, DutyKind kind, Approach approach)
        => duties.Worker(subject.Id) is Person worker && worker.Doing == kind && (kind == DutyKind.Rite || worker.Approach == approach) ? null : rules.Short(kind, approach);

    // Whoever was picked by hand, else whoever is at it already, else whoever is best placed.
    private Person Sent(Person subject, DutyKind kind, Approach approach)
        => chosenFor == subject.Id && chosen >= 0 && (session.State.People[chosen] is { IsProphet: true } or { IsFollower: true }) && rules.Trusted(session.State.People[chosen])
            ? session.State.People[chosen]
            : duties.Worker(subject.Id) is Person worker && duties.Refusal(worker, kind, subject.Id, approach) is null
                ? worker
                : duties.Best(kind, subject.Id, approach) ?? duties.Worker(subject.Id) ?? session.State.Prophet;

    private string Living(Person person)
    {
        string home = $"Lives at {headquarters.NameOf(session.Town.Sites[session.Town.Lodging(person, session.State.Cult.SanctumLevel)])}.";
        return person.Spouse >= 0 && session.State.People[person.Spouse] is { Gone: false } partner ? $"{home} Partner: {partner.Name}." : home;
    }

    private void Faithful(VBoxContainer into, Person person)
    {
        VBoxContainer card = into.Card();
        Loyalty(card, person);
        card.Note($"{person.Importance}. {Living(person)}");
        Standing(card, person);
        if (unlocks.Has(Feature.Ranks) && person.Rank != Rank.HighPriest)
        {
            Rank rank = person.Rank + 1;
            (int funds, int essence) = arts.Cost(rank);
            string title = rank == Rank.Acolyte ? "Acolyte" : "High Priest";
            string? refusal = arts.PromoteRefusal(person);
            string gains = rank > person.Rewarded ? "Every talent grows by 2, they fight and lead far better, and can win people over as you do, working down a list on their own." : "They kept the talents of this rank, and will fight, lead and win people over again.";
            gains += " Their loyalty is set to 100.";
            card.Small($"Raise to {title} ({funds.AsFunds}  {essence}{Icon.Essence.Glyph})", () => arts.Promote(person), refusal is null ? null : $"{refusal} {gains}", gains);
        }

        Duty(into, person);

        if (flock.Free(person))
        {
            CastOut(into, person);
        }
        else
        {
            HBoxContainer row = into.Row();
            row.Spring();
            row.Small("Cast out", () => { }, "Not while they are away, held or laid up.");
        }
    }

    // One click too many would lose a business or a rank that took days to win.
    private void CastOut(VBoxContainer into, Person person)
    {
        if (doubted != person.Id)
        {
            HBoxContainer row = into.Row();
            row.Spring();
            row.Small("Cast out", () => (doubted, doubtedAt) = (person.Id, Time.GetTicksMsec()), tooltip: "Frees a place under your roof.");
            return;
        }

        VBoxContainer card = into.Card();
        string holding = person.Owns >= 0 ? $" {headquarters.NameOf(session.Town.Sites[person.Owns])} goes with them." : string.Empty;
        card.Note($"Cast {person.Name} out?{holding}", Palette.Bad);
        HBoxContainer answers = card.Row();
        answers.Small("Keep them", () => doubted = -1);
        answers.Spring();
        answers.Small("Yes, cast them out", () =>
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
        HBoxContainer header = card.Row();
        string headline = duties.Words(person) is string words ? $"Duty: {words}" : "No duty";
        header.Text(headline).Explain("Whatever you choose is kept up until you say otherwise.");
        if (person.Doing is DutyKind kind && catalog.Get(kind).ForPerson)
        {
            int subject = person.Subject;
            header.Small("Find them", () =>
            {
                attention.PickPerson(subject);
                attention.Watch(subject);
            });
        }

        if (person.Doing is DutyKind held)
        {
            if ((duties.Waiting(person) ?? duties.Resting(person)) is string waiting)
            {
                card.Note(waiting, Palette.Gold);
            }
            else
            {
                string told = rules.Rate(held, person);
                card.Flow().Rates(rules.Figures(held, person), _ => told, Noticed(held), told);
            }
        }

        Rounds(card, person);

        GridContainer choices = card.Grid(2);
        foreach (DutyKind? offered in duties.Offered.Select(offered => (DutyKind?)offered).Prepend(null))
        {
            DutyKind? choice = offered;
            Button button = choices.Small(choice is DutyKind named ? catalog.Get(named).Name : "None", () =>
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
            if (person.Doing == choice)
            {
                button.ThemeTypeVariation = "SmallChosen";
            }
        }
    }

    private void Loyalty(VBoxContainer card, Person person)
    {
        bool nightly = unlocks.Has(Feature.Accounts);
        double change = daily.Spirits().Change;
        string tonight = nightly ? $" ({change:+0;-0;0} at midnight)" : string.Empty;
        bool leaving = nightly && person.Loyalty + change < daily.Breaking;
        bool shaky = leaving || person.Loyalty < flock.Shaky;
        (ProgressBar _, Label label) = card.Meter(person.Loyalty, $"Loyalty {(int)person.Loyalty}%{tonight}");
        if (nightly)
        {
            label.Explain(ledger.Loyalty);
        }

        if (!shaky)
        {
            return;
        }

        label.AddThemeColorOverride("font_color", Palette.Bad);
        card.Note(leaving ? "Leaving tonight" : "Wavering", Palette.Bad).Explain(nightly ? ledger.Loyalty : ledger.Mending);
    }

    private void Standing(VBoxContainer card, Person person)
    {
        if (person.Owns < 0)
        {
            return;
        }

        Site place = session.Town.Sites[person.Owns];
        string income = unlocks.Has(Feature.Town) && place.Type.Income > 0 ? $", {place.Type.Income.AsFunds} a day" : string.Empty;
        Label runs = card.Note($"Runs {place.Name}{income}");
        if (unlocks.Has(Feature.Town))
        {
            string gift = holdings.Gift(place.Kind) is string words ? $" {words}" : string.Empty;
            runs.Explain($"{(person.IsFollower ? "Yours." : "Convert them and it is yours.")}{gift}");
        }
    }

    private void Talents(VBoxContainer into, Person person)
    {
        HBoxContainer skills = into.Card().Row();
        foreach (Skill skill in Enum.GetValues<Skill>())
        {
            Icon icon = (Icon)((int)Icon.Charm + (int)skill);
            HBoxContainer entry = skills.Row(2);
            entry.AddChild(UiExtensions.Picture(shelf.Icon(icon), new Vector2(18, 18)));
            int level = person.Level(skill);
            entry.Tag($"{skill} {level}{(level >= flock.Mastery ? " (max)" : string.Empty)}", "Faint").Explain($"Grows with use, up to {flock.Mastery}. Raising a follower adds 2 the first time they reach a rank.");
        }
    }
}
