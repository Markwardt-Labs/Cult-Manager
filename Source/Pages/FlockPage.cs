namespace Markwardt.CultManager;

/// <summary>
/// The page listing the faithful.
/// </summary>
internal interface IFlockPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class FlockPage(IGameSession session, IAttention attention, IFlock flock, IUnlocks unlocks, ILivery livery, IDuties duties, IMissionCatalog catalog, IDailyRound daily) : IFlockPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Flock;

    /// <inheritdoc />
    public string Signature()
        => $"{flock.Capacity}|{session.State.Cult.Stage}|{string.Join(',', Members().Select(person => $"{person.Id}{person.Rank}{person.Status(session.State.Minutes)}{(int)person.Loyalty}{string.Join('.', person.Skills)}{person.Duty}{person.Loyalty < flock.Shaky}"))}|{duties.Offered.Count}|{daily.Spirits().Change}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading($"The Faithful: {flock.Count} of {flock.Capacity}");
        into.Text("Followers keep their jobs and pay tithes each night. The idle ones run your errands.", "Faint");
        if (flock.Count >= flock.Capacity)
        {
            into.Text("No room for more. Find a bigger home, or cast somebody out from their page.", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
        }

        if (unlocks.Has(Feature.Journal) && flock.Count > 0)
        {
            double change = daily.Spirits().Change;
            into.Text($"Loyalty at midnight: {change:+0;-0;0} each.", "Faint").AddThemeColorOverride("font_color", change < 0 ? Palette.Bad : Palette.Bone);
        }

        Orders(into);

        foreach (Person person in Members())
        {
            HBoxContainer row = into.Card().Row(8);
            row.AddChild(UiExtensions.Picture(livery.Likeness(person.Look), new Vector2(24, 40)));
            VBoxContainer words = row.Column(0);
            string rank = person.Rank switch
            {
                Rank.Acolyte => "  (Acolyte)",
                Rank.HighPriest => "  (High Priest)",
                _ => string.Empty,
            };
            words.Text(person.Name + rank);
            if (!person.IsProphet)
            {
                Label standing = words.Text($"{person.Title}. Loyalty {(int)person.Loyalty}%", "Faint");
                if (person.Loyalty < flock.Shaky)
                {
                    standing.AddThemeColorOverride("font_color", Palette.Bad);
                }
            }

            if (unlocks.Has(Feature.Skills))
            {
                words.Text(string.Join(", ", Enum.GetValues<Skill>().Select(skill => $"{skill} {person.Level(skill)}")), "Faint");
            }

            words.Text(person.Status(session.State.Minutes), "Faint");
            if (person.Duty is MissionKind duty)
            {
                words.Text($"Duty: {catalog.Get(duty).Name}", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
            }

            row.Action("Find", () =>
            {
                attention.PickPerson(person.Id);
                attention.Watch(person.Id);
            });
        }
    }

    private void Orders(VBoxContainer into)
    {
        if (duties.Offered.Count == 0 || !session.State.Followers.Any())
        {
            return;
        }

        VBoxContainer card = into.Card();
        int idle = session.State.Followers.Count(person => person.Duty is null);
        card.Text(idle == 0 ? "Everyone has a standing duty." : $"Give those with no duty ({idle}):");
        GridContainer choices = new() { Columns = 2 };
        card.AddChild(choices);
        foreach (MissionKind kind in duties.Offered)
        {
            MissionKind duty = kind;
            Button button = choices.Action(catalog.Get(kind).Name, () => duties.AssignRest(duty), idle == 0 ? "Everyone has a duty." : null, catalog.Get(kind).Description);
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }

        card.Action("Stand everyone down", duties.StandDown, idle == session.State.Followers.Count() ? "Nobody has a duty." : null);
    }

    private IEnumerable<Person> Members()
        => session.State.People.Where(person => person.IsProphet || person.IsFollower).OrderByDescending(person => person.IsProphet).ThenByDescending(person => person.Loyalty < flock.Shaky).ThenByDescending(person => person.Rank);
}
