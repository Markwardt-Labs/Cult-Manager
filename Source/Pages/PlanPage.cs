namespace Markwardt.CultManager;

/// <summary>
/// The page on which a mission is planned: target, team and chance.
/// </summary>
internal interface IPlanPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class PlanPage(IGameSession session, IMissionCatalog catalog, IMissionBoard board, IMissionOdds odds, IAttention attention, IFlock flock, ICrowds crowds, IHeadquarters headquarters, ILivery livery, IGameClock clock, ISignals signals) : IPlanPage
{
    private (MissionKind Plan, int Site) kept = (default, -1);

    /// <inheritdoc />
    public PageKind Kind => PageKind.Plan;

    /// <inheritdoc />
    public string Signature()
    {
        Settle();
        MissionDefinition mission = catalog.Get(attention.Plan);
        Odds chance = odds.Estimate(mission, attention.Site, attention.Person, [.. attention.Team]);
        string about = !mission.AtHome && attention.Site >= 0 ? Company(mission, session.Town.Sites[attention.Site]) : string.Empty;
        return $"{attention.Plan}|{attention.Site}|{attention.Person}|{string.Join(',', attention.Team.Order())}|{Refusal()}|{chance.Percent}|{about}|{string.Join(',', Available().Select(person => person.Id))}|{board.Cost(attention.Plan)}|{board.Expected(attention.Plan, attention.Team.Count)}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        MissionDefinition mission = catalog.Get(attention.Plan);
        HBoxContainer header = into.Row();
        header.Text(mission.Name, "Heading");
        header.Action("Back", () =>
        {
            attention.Close();
            attention.Toggle(PageKind.Missions);
        });
        into.Text(mission.Description, "Faint");
        Target(into.Card(), mission);
        Team(into.Card(), mission);

        VBoxContainer card = into.Card();
        Odds chance = odds.Estimate(mission, attention.Site, attention.Person, [.. attention.Team]);
        card.Heading(mission.Fight ? "A fight" : $"Chance: {chance.Percent}%");
        foreach (Factor factor in chance.Factors)
        {
            card.Text(mission.Fight ? factor.Reason : $"{(factor.Percent >= 0 ? "+" : string.Empty)}{factor.Percent}  {factor.Reason}", "Faint");
        }

        double real = mission.Duration / clock.Rate / 60;
        card.Text($"Takes {((double)mission.Duration).Spelled} once there ({real:0.#} real minutes at normal speed). {mission.Notice}".TrimEnd(), "Faint");
        string price = mission.Price(board.Cost(mission.Kind));
        if (price.Length > 0)
        {
            card.Text(price + ".", "Faint");
        }

        int guests = board.Expected(mission.Kind, attention.Team.Count);
        if (guests > 0)
        {
            card.Text($"{guests} would be invited now.", "Faint");
        }

        string? refusal = Refusal();
        into.Action("Begin", () =>
        {
            if (board.Launch(mission.Kind, attention.Site, attention.Person, [.. attention.Team]) is null)
            {
                attention.Close();
            }
        }, refusal);
        if (refusal is not null)
        {
            into.Text(refusal, "Faint").AddThemeColorOverride("font_color", Palette.Bad);
        }
    }

    private void Target(VBoxContainer card, MissionDefinition mission)
    {
        IReadOnlyList<Site> targets = board.Targets(mission.Kind);
        if (attention.Site < 0)
        {
            card.Text("No fitting place right now.", "Faint");
            return;
        }

        Site site = session.Town.Sites[attention.Site];
        card.Text(headquarters.NameOf(site), "Heading");
        // Who is about only matters to what is done away from home.
        if (!mission.AtHome)
        {
            card.Text(Company(mission, site), "Faint");
        }

        HBoxContainer row = card.Row();
        if (targets.Count > 1)
        {
            row.Action("<", () => Step(targets, -1), tooltip: "The place before");
            row.Action(">", () => Step(targets, 1), tooltip: "The next place");
        }

        row.Action("Show", () => attention.Watch(site.Entrance.Center));
        if (targets.Count > 1)
        {
            row.Tag($"Place {Math.Max(0, targets.ToList().FindIndex(other => other.Id == site.Id)) + 1} of {targets.Count}", "Faint");
        }
    }

    // A break-in or a knock at the door meets only those indoors; anything else reaches the pavement too.
    private string Company(MissionDefinition mission, Site site)
    {
        bool indoors = mission.Kind is MissionKind.Burglary or MissionKind.DoorKnocking;
        int count = (indoors ? crowds.Inside(site.Id) : crowds.Near(site.Id)).Count(person => !person.IsFollower && !person.IsProphet);
        string who = count == 1 ? "1 outsider" : $"{count} outsiders";
        return indoors ? $"{who} indoors now." : $"{who} in or around it now.";
    }

    private void Team(VBoxContainer card, MissionDefinition mission)
    {
        HBoxContainer header = card.Row();
        header.Text($"Team: {attention.Team.Count} chosen", "Heading");
        header.Action("Best", () =>
        {
            attention.Team.Clear();
            attention.Team.UnionWith(board.Suggest(mission.Kind));
        });
        header.Action("None", attention.Team.Clear);
        string size = mission.MinTeam == mission.MaxTeam ? $"{mission.MinTeam}" : $"{mission.MinTeam} to {mission.MaxTeam}";
        card.Text($"Takes {size}.", "Faint");
        List<Person> free = [.. Available().OrderByDescending(person => person.IsProphet).ThenByDescending(person => person.Level(mission.Skill))];
        if (free.Count == 0)
        {
            card.Text("Nobody is free.", "Faint");
        }

        foreach (Person person in free.Take(30))
        {
            HBoxContainer row = card.Row();
            row.AddChild(UiExtensions.Picture(livery.Likeness(person.Look), new Vector2(18, 30)));
            CheckBox box = new() { Text = $"{person.Name}  ({mission.Skill} {person.Level(mission.Skill)})", ButtonPressed = attention.Team.Contains(person.Id), FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, TooltipText = person.Title };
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
        }
    }

    private IEnumerable<Person> Available()
        => session.State.People.Where(flock.Free);

    // Keeps the plan sensible: a target that is still allowed, and nobody in the team who went elsewhere.
    private void Settle()
    {
        MissionDefinition mission = catalog.Get(attention.Plan);
        attention.Team.RemoveWhere(id => !flock.Free(session.State.People[id]));
        IReadOnlyList<Site> targets = board.Targets(mission.Kind);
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

        attention.PickSite(back ? kept.Site : targets.Count > 0 ? targets[0].Id : -1);
    }

    private bool Fits(MissionDefinition mission, int site)
        => site >= 0 && (mission.Targets.Contains(session.Town.Sites[site].Kind) || (mission.AtHome && site == headquarters.Base.Id));

    private string? Refusal()
    {
        MissionDefinition mission = catalog.Get(attention.Plan);
        if (board.Refusal(mission.Kind) is string refusal)
        {
            return refusal;
        }

        if (board.TargetRefusal(mission.Kind, attention.Site, attention.Person) is string target)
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
            Leader.Trusted when !attention.Team.Any(id => id == 0 || session.State.People[id].Rank >= Rank.Acolyte) => "You or an Acolyte must lead this.",
            _ => null,
        };
    }

    private void Step(IReadOnlyList<Site> targets, int step)
    {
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
