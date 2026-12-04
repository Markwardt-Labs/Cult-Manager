namespace Markwardt.CultManager;

/// <summary>
/// The page listing the missions the cult knows. What is done to one person is on their own page.
/// </summary>
internal interface IMissionsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class MissionsPage(IGameSession session, IMissionCatalog catalog, IMissionBoard board, IAttention attention) : IMissionsPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Missions;

    /// <inheritdoc />
    public string Signature()
        => string.Join('|', Known().Select(mission => $"{mission.Kind}{Refusal(mission) ?? "ok"}"));

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading("Missions");
        into.Text("Gifts and rites are given from a person's own page.", "Faint");
        foreach (IGrouping<MissionGroup, MissionDefinition> group in Known().GroupBy(mission => mission.Group).OrderBy(group => group.Key))
        {
            into.Heading(group.Key.ToString());
            foreach (MissionDefinition mission in group)
            {
                VBoxContainer card = into.Card();
                HBoxContainer top = card.Row();
                top.Text(mission.Name);
                string? refusal = Refusal(mission);
                if (mission.Direct)
                {
                    top.Action("Go", () => board.Order(mission.Kind), refusal, "Sends whoever is best placed.");
                }
                else
                {
                    top.Action("Plan", () => attention.Prepare(mission.Kind, -1, -1, board.Suggest(mission.Kind)), refusal);
                }

                card.Text(mission.Description, "Faint");
                string cost = Cost(mission);
                if (cost.Length > 0)
                {
                    card.Text(cost, "Faint");
                }

                if (refusal is not null)
                {
                    card.Text(refusal, "Faint").AddThemeColorOverride("font_color", Palette.Bad);
                }
            }
        }

        if (session.State.Cult.Stage < catalog.All.Max(mission => mission.Stage))
        {
            into.Text("More will be revealed as the cult grows.", "Faint");
        }
    }

    private IEnumerable<MissionDefinition> Known()
        => catalog.All.Where(mission => !mission.Hidden && !mission.ForPerson && mission.Stage <= session.State.Cult.Stage).OrderByDescending(mission => mission.Stage);

    private string? Refusal(MissionDefinition mission)
        => mission.Direct ? board.OrderRefusal(mission.Kind) : board.Refusal(mission.Kind);

    private string Cost(MissionDefinition mission)
    {
        List<string> parts = [];
        if (mission.Money > 0)
        {
            parts.Add($"${mission.Money}");
        }

        if (mission.Supplies > 0)
        {
            parts.Add($"{mission.Supplies} supplies");
        }

        if (mission.Pamphlets > 0)
        {
            parts.Add($"{mission.Pamphlets} pamphlets");
        }

        if (mission.Essence > 0)
        {
            parts.Add($"{mission.Essence} essence");
        }

        return parts.Count == 0 ? string.Empty : "Costs " + string.Join(", ", parts);
    }
}
