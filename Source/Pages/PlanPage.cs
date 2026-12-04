namespace Markwardt.CultManager;

/// <summary>
/// The page on which a mission is planned: target, team and chance.
/// </summary>
internal interface IPlanPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class PlanPage(IGameSession session, IMissionCatalog catalog, IMissionBoard board, IMissionOdds odds, IAttention attention, IFlock flock, ICrowds crowds, IShelf shelf) : IPlanPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Plan;

    /// <inheritdoc />
    public string Signature()
    {
        Settle();
        MissionDefinition mission = catalog.Get(attention.Plan);
        Odds chance = odds.Estimate(mission, attention.Site, attention.Person, [.. attention.Team]);
        int inside = attention.Site >= 0 ? crowds.Near(attention.Site).Count() : 0;
        return $"{attention.Plan}|{attention.Site}|{attention.Person}|{string.Join(',', attention.Team.Order())}|{Refusal()}|{chance.Percent}|{inside}|{string.Join(',', Available().Select(person => person.Id))}";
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

        card.Text($"Takes about {Hours(mission.Duration)} once there.{(mission.Crime ? $" Draws {mission.Heat} heat." : string.Empty)}", "Faint");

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
        if (mission.AtPerson)
        {
            card.Text(attention.Person >= 0 ? session.State.People[attention.Person].Name : "Click a person in town.", "Heading");
            if (attention.Person >= 0)
            {
                Person target = session.State.People[attention.Person];
                card.Text($"{target.Title}. {target.Mind}. {(int)target.Conviction}% convinced.", "Faint");
                card.Action("Show", () => attention.Watch(target.Id));
            }

            return;
        }

        IReadOnlyList<Site> targets = board.Targets(mission.Kind);
        if (attention.Site < 0)
        {
            card.Text("No fitting place right now.", "Faint");
            return;
        }

        Site site = session.Town.Sites[attention.Site];
        card.Text(site.Name, "Heading");
        string who = mission.Kind == MissionKind.Burglary ? $"{crowds.Inside(site.Id).Count(person => !person.IsFollower && !person.IsProphet)} at home" : $"{crowds.Near(site.Id).Count(person => !person.IsFollower && !person.IsProphet)} people there now";
        card.Text(site.Type.Price > 0 && mission.Kind == MissionKind.TakeOver ? $"{who}. Price ${site.Type.Price}, earns ${site.Type.Income} a day." : who + ".", "Faint");
        HBoxContainer row = card.Row();
        row.Action("<", () => Step(targets, -1), targets.Count < 2 ? "Only one place." : null);
        row.Action(">", () => Step(targets, 1), targets.Count < 2 ? "Only one place." : null);
        row.Action("Show", () => attention.Watch(site.Entrance.Center));
        row.Tag($"{targets.Count} possible", "Faint");
    }

    private void Team(VBoxContainer card, MissionDefinition mission)
    {
        HBoxContainer header = card.Row();
        header.Text($"Team {attention.Team.Count} ({(mission.MinTeam == mission.MaxTeam ? $"{mission.MinTeam}" : $"{mission.MinTeam} to {mission.MaxTeam}")})", "Heading");
        header.Action("Best", () =>
        {
            attention.Team.Clear();
            attention.Team.UnionWith(board.Suggest(mission.Kind));
        });
        header.Action("None", attention.Team.Clear);
        List<Person> free = [.. Available().OrderByDescending(person => person.IsProphet).ThenByDescending(person => person.Level(mission.Skill))];
        if (free.Count == 0)
        {
            card.Text("Nobody is free.", "Faint");
        }

        foreach (Person person in free.Take(30))
        {
            HBoxContainer row = card.Row();
            row.AddChild(UiExtensions.Picture(shelf.Likeness(person.Look), new Vector2(18, 30)));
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
        if (!mission.AtPerson)
        {
            IReadOnlyList<Site> targets = board.Targets(mission.Kind);
            if (attention.Site < 0 || !mission.Targets.Contains(session.Town.Sites[attention.Site].Kind))
            {
                attention.PickSite(targets.Count > 0 ? targets[0].Id : -1);
            }
        }
    }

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

        return mission.NeedsProphet && !attention.Team.Contains(0) ? "The prophet must lead this." : null;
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

    private string Hours(int minutes)
        => minutes < 60 ? $"{minutes} minutes" : $"{minutes / 60.0:0.#} hours";
}
