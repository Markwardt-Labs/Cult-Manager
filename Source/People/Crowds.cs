namespace Markwardt.CultManager;

/// <summary>
/// Answers who can be found where.
/// </summary>
internal interface ICrowds
{
    /// <summary>
    /// Tells whether somebody can be seen out of doors.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>Whether they are in view.</returns>
    bool Visible(Person person);

    /// <summary>
    /// Gets who has arrived at a place.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <returns>Those inside it or standing in it.</returns>
    IEnumerable<Person> Inside(int site);

    /// <summary>
    /// Gets who is at a place or within earshot of it.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <returns>Those inside, and those out of doors close by.</returns>
    IEnumerable<Person> Near(int site);

    /// <summary>
    /// Gets the townsfolk with time to themselves who are close enough to a place to come by it, indoors or out.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <returns>Them.</returns>
    IEnumerable<Person> Passing(int site);
}

/// <inheritdoc />
internal sealed class Crowds(IGameSession session, ITimetable timetable) : ICrowds
{
    private readonly float earshot = 8f;
    private readonly float errand = 40f;

    /// <inheritdoc />
    public bool Visible(Person person)
    {
        if (person.Gone || person.JailedUntil > session.State.Minutes)
        {
            return false;
        }

        // The player must always be able to find the prophet, so they wait at the door instead of going in.
        return person.IsProphet || person.At < 0 || person.IsMoving || person.Outside || person.Activity == Activity.Patrolling || session.Town.Sites[person.At].Type.Outdoor;
    }

    /// <inheritdoc />
    public IEnumerable<Person> Inside(int site)
        => session.State.People.Where(person => !person.Gone && person.At == site && !person.IsMoving && person.JailedUntil <= session.State.Minutes);

    /// <inheritdoc />
    public IEnumerable<Person> Near(int site)
    {
        Site place = session.Town.Sites[site];
        float reach = earshot + (place.Type.Outdoor ? Math.Max(place.Type.Width, place.Type.Depth) / 2f : 0f);
        Vector2 middle = Middle(place);
        return session.State.People.Where(person => (!person.Gone && person.At == site && person.JailedUntil <= session.State.Minutes) || (Visible(person) && person.Position.DistanceTo(middle) <= reach));
    }

    /// <inheritdoc />
    public IEnumerable<Person> Passing(int site)
    {
        Vector2 middle = Middle(session.Town.Sites[site]);
        double now = session.State.Minutes;
        return session.State.People.Where(person => !person.Gone && !person.IsFollower && !person.IsProphet && person.Mission == 0 && !person.Attending
            && person.JailedUntil <= now && person.HurtUntil <= now && person.Position.DistanceTo(middle) <= errand && timetable.At(person, now).Block == TimeBlock.Free);
    }

    private Vector2 Middle(Site place)
        => place.Type.Outdoor ? place.Center : place.Entrance.Center;
}
