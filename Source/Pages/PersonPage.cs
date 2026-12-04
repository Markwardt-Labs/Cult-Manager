namespace Markwardt.CultManager;

/// <summary>
/// The page about one person.
/// </summary>
internal interface IPersonPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class PersonPage(IGameSession session, IAttention attention, IMissionBoard board, IFlock flock, IShelf shelf) : IPersonPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Person;

    /// <inheritdoc />
    public string Signature()
    {
        if (attention.Person < 0)
        {
            return "none";
        }

        Person person = session.State.People[attention.Person];
        return $"{person.Id}|{(int)person.Conviction}|{person.IsFollower}|{(int)person.Loyalty}|{person.Status(session.State.Minutes)}|{person.At}|{string.Join(',', person.Skills)}|{board.Refusal(MissionKind.HaveAWord)}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        if (attention.Person < 0)
        {
            return;
        }

        Person person = session.State.People[attention.Person];
        HBoxContainer header = into.Row(10);
        header.AddChild(UiExtensions.Picture(shelf.Likeness(person.Look), new Vector2(48, 80)));
        VBoxContainer name = header.Column(2);
        name.Heading(person.Name);
        name.Text(person.IsProphet ? "Voice of the Open Eye" : person.Title, "Faint");
        name.Text(person.Status(session.State.Minutes), "Faint");

        VBoxContainer card = into.Card();
        if (person.IsProphet)
        {
            card.Text("Right-click in town to walk. Keep the camera on yourself with Follow.", "Faint");
        }
        else if (person.IsFollower)
        {
            card.Text($"Loyalty {(int)person.Loyalty}%", person.Loyalty < 30 ? "Heading" : string.Empty);
            card.Text($"Experience {person.Experience}", "Faint");
        }
        else
        {
            card.Text($"{person.Mind}.");
            card.Text($"Convinced: {(int)person.Conviction}% (joins at 75%)", "Faint");
            card.AddChild(new ProgressBar { Value = person.Conviction / 75 * 100, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) });
        }

        if (!person.IsProphet)
        {
            card.Text($"Lives at {session.Town.Sites[person.Home].Name}.", "Faint");
            if (person.Work >= 0)
            {
                card.Text($"Works at {session.Town.Sites[person.Work].Name}.", "Faint");
            }
        }

        HBoxContainer skills = into.Card().Row(10);
        foreach (Skill skill in Enum.GetValues<Skill>())
        {
            Icon icon = (Icon)((int)Icon.Charm + (int)skill);
            skills.AddChild(UiExtensions.Picture(shelf.Icon(icon), new Vector2(22, 22), skill.ToString()));
            skills.Tag($"{person.Level(skill)}").TooltipText = skill.ToString();
        }

        into.Action("Follow with camera", () => attention.Watch(person.Id));
        if (!person.IsProphet && !person.IsFollower)
        {
            string? refusal = board.Refusal(MissionKind.HaveAWord) ?? board.TargetRefusal(MissionKind.HaveAWord, -1, person.Id);
            into.Action("Have a word", () => attention.Prepare(MissionKind.HaveAWord, -1, person.Id, board.Suggest(MissionKind.HaveAWord)), refusal);
        }

        if (person.IsFollower && flock.Free(person))
        {
            into.Action("Cast out", () => flock.Lose(person, $"{person.Name} was cast out."), tooltip: "Frees a place in the sanctum.");
        }
    }
}
