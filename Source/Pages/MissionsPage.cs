namespace Markwardt.CultManager;

/// <summary>
/// The page listing the missions the cult knows. What is done to one person is on their own page.
/// </summary>
internal interface IMissionsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class MissionsPage(IGameSession session, IMissionCatalog catalog, IMissionBoard board, IAttention attention, IHeadquarters headquarters, IMissionOdds odds) : IMissionsPage
{
    private readonly List<Action> live = [];

    /// <inheritdoc />
    public PageKind Kind => PageKind.Missions;

    /// <inheritdoc />
    public string Title => "Missions";

    /// <inheritdoc />
    public string About => "One-off undertakings. Everyday work is under Duties, and people are won over from their own page. Point at a mission to read what it is.";

    /// <inheritdoc />
    public string Signature()
        => $"{string.Join('|', Known().Select(mission => $"{mission.Kind}{Refusal(mission) ?? "ok"}{(mission.Direct ? string.Empty : Again(mission))}"))}|{string.Join(',', session.State.Missions.Select(mission => $"{mission.Id}{mission.Phase}{mission.Members.Count}{Chance(mission)}"))}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        live.Clear();
        UnderWay(into);
        foreach (IGrouping<MissionGroup, MissionDefinition> group in Known().GroupBy(mission => mission.Group).OrderBy(group => group.Key))
        {
            into.Section(group.Key.ToString());
            foreach (MissionDefinition mission in group)
            {
                VBoxContainer card = into.Card();
                HBoxContainer top = card.Row();
                top.Line(mission.Name).Explain(mission.Description);
                string? refusal = Refusal(mission);
                if (mission.Direct)
                {
                    top.Small("Go", () => board.Order(mission.Kind), refusal, $"{mission.Description} Sends whoever is best placed.");
                }
                else
                {
                    if (Again(mission) is { Length: > 0 } again)
                    {
                        // A button that cannot be pressed shows only its refusal, which must still say who and where.
                        top.Small("Again", () => board.Repeat(mission.Kind), board.RepeatRefusal(mission.Kind) is null ? null : again, again);
                    }

                    top.Small("Plan", () => attention.Prepare(mission.Kind, -1, board.Suggest(mission.Kind)), refusal, mission.Description);
                }

                string cost = mission.Price(board.Cost(mission.Kind));
                if (cost.Length > 0 || refusal is not null)
                {
                    HBoxContainer foot = card.Row(8);
                    if (cost.Length > 0)
                    {
                        foot.Tag(cost, "Faint");
                    }

                    if (refusal is not null)
                    {
                        Label why = foot.Line(refusal, "Faint");
                        why.AddThemeColorOverride("font_color", Palette.Bad);
                        why.HorizontalAlignment = HorizontalAlignment.Right;
                        why.Explain(refusal);
                    }
                }
            }
        }

        if (session.State.Cult.ReputationLevel < catalog.All.Max(mission => mission.ReputationLevel))
        {
            into.Note("More will be revealed as the cult grows.");
        }
    }

    /// <inheritdoc />
    public void Update()
    {
        foreach (Action tell in live)
        {
            tell();
        }
    }

    private void UnderWay(VBoxContainer into)
    {
        if (session.State.Missions.Count == 0)
        {
            return;
        }

        into.Section("Under way");
        foreach (Mission mission in session.State.Missions)
        {
            Mission current = mission;
            VBoxContainer card = into.Card();
            string heading = $"{catalog.Get(mission.Kind).Name} ({mission.Members.Count}), {headquarters.NameOf(session.Town.Sites[mission.Site])}";
            card.Line(heading).Explain(heading);
            HBoxContainer row = card.Row();
            Label progress = row.Line(string.Empty, "Faint");
            string chance = Chance(mission);
            Action tell = () =>
            {
                string stage = $"{char.ToUpperInvariant(board.Stage(current)[0])}{board.Stage(current)[1..]}";
                progress.Text = chance.Length > 0 ? $"{stage}. {chance}" : stage;
                progress.TooltipText = progress.Text.Wrapped;
                progress.MouseFilter = Control.MouseFilterEnum.Pass;
            };
            tell();
            live.Add(tell);
            row.Small("Watch", () =>
            {
                if (current.Members.Count > 0)
                {
                    attention.Watch(current.Members[0]);
                }
            });
            string paid = catalog.Get(current.Kind).Price(board.Cost(current.Kind)).Length > 0 ? " What was paid is not returned." : string.Empty;
            row.Small("Call back", () => board.Recall(current), current.Phase == MissionPhase.Fighting ? "Fighting" : null, $"Call them back.{paid}");
        }
    }

    // Nothing for what cannot fail or is settled by fighting.
    private string Chance(Mission mission)
        => catalog.Get(mission.Kind) is { Fight: false, Certain: false } definition ? $"{odds.Estimate(definition, mission.Site, mission.Members).Percent}% chance" : string.Empty;

    // Who would go where, told before the button is pressed; nothing for what was never planned.
    private string Again(MissionDefinition mission)
    {
        if (board.Next(mission.Kind) is not Outing next)
        {
            return string.Empty;
        }

        string team = string.Join(", ", next.Members.Take(3).Select(id => session.State.People[id].Name));
        string more = next.Members.Count > 3 ? $" and {next.Members.Count - 3} more" : string.Empty;
        return $"{headquarters.NameOf(session.Town.Sites[next.Site])}: {team}{more}.{(board.RepeatRefusal(mission.Kind) is string refusal ? $" {refusal}" : string.Empty)}";
    }

    private IEnumerable<MissionDefinition> Known()
        => catalog.All.Where(mission => !mission.Hidden && mission.ReputationLevel <= session.State.Cult.ReputationLevel).OrderByDescending(mission => mission.ReputationLevel);

    private string? Refusal(MissionDefinition mission)
        => mission.Direct ? board.OrderRefusal(mission.Kind) : board.Refusal(mission.Kind) ?? (board.Targets(mission.Kind).Count == 0 ? "There is nowhere to do it." : null);
}
