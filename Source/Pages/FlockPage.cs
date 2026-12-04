namespace Markwardt.CultManager;

/// <summary>
/// The page listing the faithful.
/// </summary>
internal interface IFlockPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class FlockPage(IGameSession session, IAttention attention, IFlock flock, IUnlocks unlocks, ILivery livery) : IFlockPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Flock;

    /// <inheritdoc />
    public string Signature()
        => $"{flock.Capacity}|{session.State.Cult.Stage}|{string.Join(',', Members().Select(person => $"{person.Id}{person.Rank}{person.Status(session.State.Minutes)}{(int)(person.Loyalty / 5)}"))}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading($"The Faithful: {flock.Count} of {flock.Capacity}");
        into.Text("Followers keep their jobs and pay tithes each night. The idle ones run your errands.", "Faint");
        if (flock.Count >= flock.Capacity)
        {
            into.Text("No room for more. Find a bigger home, or cast somebody out from their page.", "Faint").AddThemeColorOverride("font_color", Palette.Gold);
        }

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
                words.Text($"{person.Title}. Loyalty {(int)person.Loyalty}%", "Faint");
            }

            if (unlocks.Has(Feature.Skills))
            {
                words.Text(string.Join(' ', Enum.GetValues<Skill>().Select(skill => $"{skill.ToString()[..3]} {person.Level(skill)}")), "Faint");
            }

            words.Text(person.Status(session.State.Minutes), "Faint");
            row.Action("Find", () =>
            {
                attention.PickPerson(person.Id);
                attention.Watch(person.Id);
            });
        }
    }

    private IEnumerable<Person> Members()
        => session.State.People.Where(person => person.IsProphet || person.IsFollower).OrderByDescending(person => person.IsProphet).ThenByDescending(person => person.Rank);
}
