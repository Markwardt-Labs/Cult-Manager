namespace Markwardt.CultManager;

/// <summary>
/// The page listing the missions the cult knows.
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
        => string.Join('|', Known().Select(mission => board.Refusal(mission.Kind) ?? "ok"));

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading("Missions");
        into.Text("Choose a mission, then a target and a team.", "Faint");
        foreach (MissionDefinition mission in Known())
        {
            VBoxContainer card = into.Card();
            HBoxContainer top = card.Row();
            top.Text(mission.Name, "Heading");
            string? refusal = board.Refusal(mission.Kind);
            top.Action("Plan", () => attention.Prepare(mission.Kind, -1, -1, board.Suggest(mission.Kind)), refusal);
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

        if (session.State.Cult.Stage < 20)
        {
            into.Text("More will be revealed as the cult grows.", "Faint");
        }
    }

    private IEnumerable<MissionDefinition> Known()
        => catalog.All.Where(mission => mission.Stage <= session.State.Cult.Stage).OrderByDescending(mission => mission.Stage);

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
