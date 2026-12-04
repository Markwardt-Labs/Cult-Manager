namespace Markwardt.CultManager;

/// <summary>
/// The page about one place.
/// </summary>
internal interface ISitePage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SitePage(IGameSession session, IAttention attention, IMissionCatalog catalog, IMissionBoard board, ICrowds crowds, IShelf shelf) : ISitePage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Site;

    /// <inheritdoc />
    public string Signature()
    {
        if (attention.Site < 0)
        {
            return "none";
        }

        CultState cult = session.State.Cult;
        return $"{attention.Site}|{string.Join(',', crowds.Inside(attention.Site).Select(person => person.Id))}|{cult.Protected.Contains(attention.Site)}|{cult.Owned.Contains(attention.Site)}|{string.Join(',', Here().Select(mission => board.Refusal(mission.Kind) ?? board.TargetRefusal(mission.Kind, attention.Site, -1) ?? "ok"))}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        if (attention.Site < 0)
        {
            return;
        }

        Site site = session.Town.Sites[attention.Site];
        CultState cult = session.State.Cult;
        into.Heading(site.Kind == SiteKind.Headquarters ? "Your Sanctum" : site.Name);
        into.Text(site.Type.Blurb, "Faint");
        if (!site.Type.Outdoor && site.Type.Residents == 0 && site.Type.CloseHour - site.Type.OpenHour != 24)
        {
            into.Text($"Open {site.Type.OpenHour:00}:00 to {site.Type.CloseHour:00}:00", "Faint");
        }

        if (site.Type.Protection > 0 || site.Type.Income > 0)
        {
            string standing = cult.Owned.Contains(site.Id) ? $"Yours. Earns ${site.Type.Income} a day." : cult.Protected.Contains(site.Id) ? $"Pays you ${site.Type.Protection} a day." : "Independent.";
            into.Card().Text(standing);
        }

        List<MissionDefinition> missions = [.. Here()];
        if (missions.Count > 0)
        {
            into.Heading("Do here");
            foreach (MissionDefinition mission in missions)
            {
                string? refusal = board.Refusal(mission.Kind) ?? board.TargetRefusal(mission.Kind, site.Id, -1);
                into.Action(mission.Name, () => attention.Prepare(mission.Kind, site.Id, -1, board.Suggest(mission.Kind)), refusal, mission.Description);
            }
        }

        if (site.Kind == SiteKind.Headquarters)
        {
            into.Action("Manage the sanctum", () => attention.Toggle(PageKind.Sanctum));
        }

        List<Person> inside = [.. crowds.Inside(site.Id)];
        into.Heading($"Here now: {inside.Count}");
        foreach (Person person in inside.Take(24))
        {
            HBoxContainer row = into.Row();
            row.AddChild(UiExtensions.Picture(shelf.Likeness(person.Look), new Vector2(18, 30)));
            Button button = row.Action($"{person.Name}{(person.IsFollower ? "  (faithful)" : string.Empty)}", () => attention.PickPerson(person.Id), tooltip: person.Title);
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ClipText = true;
        }
    }

    private IEnumerable<MissionDefinition> Here()
        => catalog.All.Where(mission => mission.Stage <= session.State.Cult.Stage && mission.Targets.Contains(session.Town.Sites[attention.Site].Kind));
}
