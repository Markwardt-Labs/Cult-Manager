namespace Markwardt.CultManager;

/// <summary>
/// The page on which a mission is planned: target, team and chance.
/// </summary>
internal interface IPlanPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class PlanPage(IGameSession session, IMissionCatalog catalog, IMissionBoard board, IMissionOdds odds, IAttention attention, IFlock flock, ICrowds crowds, IHeadquarters headquarters, ILivery livery, IWardrobe wardrobe, IGameClock clock, ISignals signals, IDuties duties) : IPlanPage
{
    private readonly List<Action> live = [];
    private (MissionKind Plan, int Site) kept = (default, -1);

    /// <inheritdoc />
    public PageKind Kind => PageKind.Plan;

    /// <inheritdoc />
    public string Title => catalog.Get(attention.Plan).Name;

    /// <inheritdoc />
    public string About => catalog.Get(attention.Plan).Description;

    /// <inheritdoc />
    public string Signature()
    {
        Settle();
        // Only what adds, removes or reorders anything: what merely reads differently is updated in place.
        MissionDefinition mission = catalog.Get(attention.Plan);
        return $"{attention.Plan}|{attention.Site}|{board.Targets(mission.Kind).Count > 1}|{string.Join(',', Free(mission).Select(person => $"{person.Id}.{person.Look}"))}";
    }

    /// <inheritdoc />
    public void Update()
    {
        // As with a page built afresh, nothing shifts while a button is held down.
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
        MissionDefinition mission = catalog.Get(attention.Plan);
        Target(into.Card(), mission);

        // The verdict and the order stand above the team, so that they stay in view while it is picked.
        VBoxContainer card = into.Card();
        HBoxContainer verdict = card.Row();
        Label heading = verdict.Line(string.Empty, "Section");
        verdict.Small("Back", () =>
        {
            attention.Close();
            attention.Toggle(PageKind.Missions);
        }, tooltip: "Back to the missions.");
        Button begin = verdict.Action("Begin", () =>
        {
            if (board.Launch(mission.Kind, attention.Site, [.. attention.Team]) is null)
            {
                attention.Close();
            }
        });
        VBoxContainer factors = card.Column(0);
        VBoxContainer warnings = card.Column(0);

        // A fight takes as long as it takes.
        double real = mission.Duration / clock.Rate / 60;
        string takes = mission.Fight ? string.Empty : $"Takes {((double)mission.Duration).Spelled}. ";
        if ($"{takes}{mission.Notice(session.State.Wariness)}".TrimEnd() is { Length: > 0 } timing)
        {
            Label lasting = card.Note(timing);
            if (!mission.Fight)
            {
                lasting.Explain($"Once there. About {real:0.#} real minutes at normal speed.");
            }
        }

        string price = mission.Price(board.Cost(mission.Kind));
        if (price.Length > 0)
        {
            card.Note(price + ".");
        }

        Label invited = card.Note(string.Empty);
        Team(into.Card(), mission);

        Keep(() =>
        {
            Odds chance = odds.Estimate(mission, attention.Site, [.. attention.Team]);
            heading.Text = mission.Fight ? "A fight" : $"Chance: {chance.Percent}%";
            List<string> lines = [.. chance.Factors.Select(factor => mission.Fight ? factor.Reason : $"{(factor.Percent >= 0 ? "+" : string.Empty)}{factor.Percent}  {factor.Reason}")];
            List<string> about = [.. chance.Factors.Select(factor => factor.About)];
            int sum = chance.Factors.Sum(factor => factor.Percent);
            if (!mission.Fight && chance.Factors.Count > 0 && (sum < 5 || sum > 97))
            {
                lines.Add("Never below 5% or above 97%.");
                about.Add("However it adds up, some chance and some doubt always remain.");
            }

            Lines(factors, lines);
            Hints(factors, about);
            Lines(warnings, [.. Warnings(mission).Select(warning => warning.Words)], Palette.Gold);
            Hints(warnings, [.. Warnings(mission).Select(warning => warning.About)]);
            int guests = board.Expected(mission.Kind, attention.Team.Count);
            Say(invited, guests > 0 ? $"Invites {guests}" : string.Empty);
            string? refusal = Refusal();
            begin.Disabled = refusal is not null;
            begin.TooltipText = (refusal ?? string.Empty).Wrapped;
        });
    }

    private void Target(VBoxContainer card, MissionDefinition mission)
    {
        if (attention.Site < 0)
        {
            card.Note("No fitting place right now.");
            return;
        }

        Site site = session.Town.Sites[attention.Site];
        bool several = board.Targets(mission.Kind).Count > 1;
        HBoxContainer row = card.Row();
        Label name = row.Line(string.Empty, "Section");
        Keep(() =>
        {
            name.Text = headquarters.NameOf(site);
            name.TooltipText = name.Text;
            name.MouseFilter = Control.MouseFilterEnum.Pass;
        });
        if (several)
        {
            row.Small("<", () => Step(-1), tooltip: "The place before");
            row.Small(">", () => Step(1), tooltip: "The next place");
        }

        row.Small("Show", () => attention.Watch(site.Entrance.Center));
        if (mission.Kind == MissionKind.Racket)
        {
            card.Note($"Pays {site.Type.Protection.AsFunds} a day.");
        }

        if (mission.Kind == MissionKind.Blackmail)
        {
            Label mark = card.Note(string.Empty);
            Keep(() => Say(mark, session.State.NextOfficial is Person official ? $"Target: {official.Name}" : string.Empty));
        }

        // Who is about only matters to what is done away from home.
        Label company = card.Note(string.Empty);
        Keep(() =>
        {
            IReadOnlyList<Site> targets = board.Targets(mission.Kind);
            string place = several ? $"Place {Math.Max(0, targets.ToList().FindIndex(other => other.Id == site.Id)) + 1} of {targets.Count}. " : string.Empty;
            Say(company, $"{place}{(mission.AtHome ? string.Empty : Company(mission, site))}".TrimEnd());
        });
    }

    // A break-in meets only those indoors; anything else reaches the pavement too.
    private string Company(MissionDefinition mission, Site site)
    {
        bool indoors = mission.Kind == MissionKind.Burglary;
        int count = (indoors ? crowds.Inside(site.Id) : crowds.Near(site.Id)).Count(person => !person.IsFollower && !person.IsProphet);
        string who = count == 1 ? "1 outsider" : $"{count} outsiders";
        return indoors ? $"{who} indoors." : $"{who} nearby.";
    }

    private void Team(VBoxContainer card, MissionDefinition mission)
    {
        HBoxContainer header = card.Row();
        Label chosen = header.Line(string.Empty, "Section");
        string size = mission.MinTeam == mission.MaxTeam ? $"{mission.MinTeam}" : $"{mission.MinTeam} to {mission.MaxTeam}";
        Keep(() => chosen.Text = $"Team: {attention.Team.Count}");
        header.Tag($"takes {size}", "Faint").Explain($"The number by each name is their {mission.Skill.ToString().ToLowerInvariant()}.");
        header.Small("Best", () =>
        {
            attention.Team.Clear();
            attention.Team.UnionWith(board.Suggest(mission.Kind));
        }, tooltip: "Idle followers first, then the ablest. One on a duty is picked only when needed.");
        header.Small("None", attention.Team.Clear, tooltip: "Choose nobody.");
        List<Person> free = [.. Free(mission)];
        if (free.Count == 0)
        {
            card.Note("Nobody is free.");
        }

        Label away = card.Note(string.Empty);
        Keep(() => Say(away, Away()));

        foreach (Person person in free)
        {
            HBoxContainer row = card.Row();
            row.AddChild(UiExtensions.Picture(livery.Likeness(wardrobe.Portrait(person)), new Vector2(14, 24)));
            CheckBox box = new() { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, ThemeTypeVariation = "Tick" };
            int id = person.Id;
            box.Toggled += on =>
            {
                if (!on)
                {
                    attention.Team.Remove(id);
                }
                else if (attention.Team.Count < mission.MaxTeam)
                {
                    attention.Team.Add(id);
                }
                else
                {
                    box.SetPressedNoSignal(false);
                }
            };
            row.AddChild(box);
            // They go back to it afterwards, but it waits meanwhile.
            Label busy = row.Tag("busy", "Faint");
            busy.AddThemeColorOverride("font_color", Palette.Gold);
            Keep(() =>
            {
                box.Text = $"{person.Name}  {person.Level(mission.Skill)}";
                box.SetPressedNoSignal(attention.Team.Contains(id));
                bool full = attention.Team.Count >= mission.MaxTeam && !attention.Team.Contains(id);
                box.Disabled = full;
                box.TooltipText = full ? $"No more than {mission.MaxTeam} can go." : $"{person.Title}. {mission.Skill} {person.Level(mission.Skill)}.";
                string who = person.IsProphet ? "You are" : $"{person.Name.Split(' ')[0]} is";
                string? doing = duties.Words(person);
                busy.Visible = doing is not null;
                if (doing is not null)
                {
                    busy.Explain($"{who} now {char.ToLowerInvariant(doing[0])}{doing[1..].TrimEnd('.')}.");
                }
            });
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

    private void Hints(VBoxContainer stack, IReadOnlyList<string> hints)
    {
        for (int i = 0; i < hints.Count; i++)
        {
            stack.GetChild<Label>(i).Explain(hints[i]);
        }
    }

    // As many lines as there are things to say, in a stack that takes no room when there are none.
    private void Lines(VBoxContainer stack, IReadOnlyList<string> lines, Color? color = null)
    {
        while (stack.GetChildCount() < lines.Count)
        {
            Label added = stack.Text(string.Empty, "Faint");
            if (color is Color tint)
            {
                added.AddThemeColorOverride("font_color", tint);
            }
        }

        for (int i = 0; i < stack.GetChildCount(); i++)
        {
            Say(stack.GetChild<Label>(i), i < lines.Count ? lines[i] : string.Empty);
        }

        stack.Visible = lines.Count > 0;
    }

    private IEnumerable<(string Words, string About)> Warnings(MissionDefinition mission)
    {
        if (mission.Fight)
        {
            (int officers, int riot) = board.Opposition(mission.Kind, attention.Team.Count);
            string armoured = riot > 0 ? $" and {riot} riot police" : string.Empty;
            yield return ($"Against {officers} officers{armoured}", "If you lose, the prophet is jailed if there, and each follower is jailed or laid up.");
        }
        else if (mission.Crime && !mission.Certain)
        {
            yield return ("Arrest risk if it fails: 1 in 4 each", "Each of the team may be taken.");
        }

        string price = mission.Price(board.Cost(mission.Kind));
        if (!mission.Certain && price.Length > 0)
        {
            string cost = price["Costs ".Length..];
            yield return ($"{(mission.Fight || mission.Kind == MissionKind.Election ? "Lose" : "Fail")} and the {cost} are gone", mission.Kind == MissionKind.Election ? "If the count goes against you. You can stand again." : "What is paid is not returned, whether or not it comes off.");
        }

        if (Full(mission))
        {
            yield return ("Home full: nobody can join", "No room under your roof for anybody new tonight.");
        }
    }

    // Who is missing from the list, and why, so that a short team is no mystery.
    private string Away()
    {
        GameState state = session.State;
        List<Person> gone = [.. state.People.Where(person => (person.IsFollower || person.IsProphet) && !flock.Free(person))];
        if (gone.Count == 0)
        {
            return string.Empty;
        }

        int jailed = gone.Count(person => person.JailedUntil > state.Minutes);
        int hurt = gone.Count(person => person.JailedUntil <= state.Minutes && person.HurtUntil > state.Minutes);
        int errands = gone.Count - jailed - hurt;
        List<string> parts = [];
        if (errands > 0)
        {
            parts.Add($"{errands} on errands");
        }

        if (jailed > 0)
        {
            parts.Add($"{jailed} in a cell");
        }

        if (hurt > 0)
        {
            parts.Add($"{hurt} laid up");
        }

        return $"Away: {string.Join(", ", parts)}.";
    }

    private bool Full(MissionDefinition mission)
        => mission.Kind == MissionKind.Vigil && flock.Count >= flock.Capacity;

    // Those who can go, the prophet first and then the most able.
    private IEnumerable<Person> Free(MissionDefinition mission)
        => session.State.People.Where(flock.Free).OrderByDescending(person => person.IsProphet).ThenByDescending(person => person.Doing is null).ThenByDescending(person => person.Level(mission.Skill));

    // Keeps the plan sensible: a target that is still allowed, and nobody in the team who went elsewhere.
    private void Settle()
    {
        MissionDefinition mission = catalog.Get(attention.Plan);
        attention.Team.RemoveWhere(id => !flock.Free(session.State.People[id]));
        if (Fits(mission, attention.Site))
        {
            kept = (mission.Kind, attention.Site);
            return;
        }

        // Only a click on the wrong building goes back; a plan begun afresh starts with an allowed target.
        bool back = attention.Site >= 0 && kept.Plan == mission.Kind && Fits(mission, kept.Site);
        if (back)
        {
            signals.Play(Cue.Failure);
        }

        attention.PickSite(back ? kept.Site : Best(mission, board.Targets(mission.Kind)));
    }

    // A plan opens on the place likeliest to come off, such as an empty house, and the nearest of equals.
    private int Best(MissionDefinition mission, IReadOnlyList<Site> targets)
    {
        Vector2 home = headquarters.Base.Entrance.Center;
        List<int> team = [.. attention.Team];
        return targets.OrderByDescending(site => odds.Estimate(mission, site.Id, team).Percent)
            .ThenBy(site => site.Entrance.Center.DistanceSquaredTo(home))
            .FirstOrDefault()?.Id ?? -1;
    }

    private bool Fits(MissionDefinition mission, int site)
        => site >= 0 && mission.Fits(session.Town.Sites[site], headquarters.Base);

    private string? Refusal()
    {
        MissionDefinition mission = catalog.Get(attention.Plan);
        if (board.Refusal(mission.Kind) is string refusal)
        {
            return refusal;
        }

        if (board.TargetRefusal(mission.Kind, attention.Site) is string target)
        {
            return target;
        }

        if (attention.Team.Count < mission.MinTeam)
        {
            return $"Choose at least {mission.MinTeam}.";
        }

        return mission.Leader switch
        {
            Leader.Prophet when !attention.Team.Contains(0) => "The prophet must lead this.",
            Leader.Trusted when !attention.Team.Any(id => id == 0 || session.State.People[id].Rank >= Rank.Acolyte) => session.State.Followers.Any(person => person.Rank >= Rank.Acolyte) ? "You or an Acolyte must lead this." : "You must lead this.",
            _ => null,
        };
    }

    private void Step(int step)
    {
        IReadOnlyList<Site> targets = board.Targets(attention.Plan);
        if (targets.Count == 0)
        {
            return;
        }

        int index = Math.Max(0, targets.ToList().FindIndex(site => site.Id == attention.Site));
        Site next = targets[(index + step + targets.Count) % targets.Count];
        attention.PickSite(next.Id);
        attention.Watch(next.Entrance.Center);
    }
}
