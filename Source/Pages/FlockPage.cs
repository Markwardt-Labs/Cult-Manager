namespace Markwardt.CultManager;

/// <summary>
/// The page listing the faithful.
/// </summary>
internal interface IFlockPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class FlockPage(IGameSession session, IAttention attention, IFlock flock, IShelf shelf) : IFlockPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Flock;

    /// <inheritdoc />
    public string Signature()
        => $"{flock.Capacity}|{string.Join(',', Members().Select(person => $"{person.Id}{person.Status(session.State.Minutes)}{(int)(person.Loyalty / 5)}"))}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading($"The Faithful: {flock.Count} of {flock.Capacity}");
        into.Text("Followers keep their jobs and pay tithes. Any who are idle will answer your call.", "Faint");
        foreach (Person person in Members())
        {
            HBoxContainer row = into.Card().Row(8);
            row.AddChild(UiExtensions.Picture(shelf.Likeness(person.Look), new Vector2(24, 40)));
            VBoxContainer words = row.Column(0);
            words.Text(person.Name);
            string skills = string.Join(' ', Enum.GetValues<Skill>().Select(skill => $"{skill.ToString()[..3]} {person.Level(skill)}"));
            words.Text(person.IsProphet ? skills : $"{person.Title}. Loyalty {(int)person.Loyalty}%", "Faint");
            if (!person.IsProphet)
            {
                words.Text(skills, "Faint");
            }

            words.Text(person.Status(session.State.Minutes), "Faint");
            row.Action("Find", () =>
            {
                attention.PickPerson(person.Id);
                attention.Watch(person.Id);
            });
        }

        if (flock.Count == 0)
        {
            into.Text("Nobody yet. Hand out pamphlets, then have a word with whoever seems to be listening.", "Faint");
        }

        int curious = session.State.People.Count(person => !person.IsFollower && !person.IsProphet && person.Conviction >= 20);
        into.Heading($"Curious souls: {curious}");
        foreach (Person person in session.State.People.Where(person => !person.IsFollower && !person.IsProphet && person.Conviction >= 20).OrderByDescending(person => person.Conviction).Take(8))
        {
            into.Action($"{person.Name}  {(int)person.Conviction}%", () =>
            {
                attention.PickPerson(person.Id);
                attention.Watch(person.Id);
            }, tooltip: person.Title);
        }
    }

    private IEnumerable<Person> Members()
        => session.State.People.Where(person => person.IsProphet || person.IsFollower);
}
