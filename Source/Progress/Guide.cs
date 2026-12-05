namespace Markwardt.CultManager;

/// <summary>
/// Takes the player to where something can be done.
/// </summary>
internal interface IGuide
{
    /// <summary>
    /// Gets the nearest stranger out of doors, with time to talk, who would hear the prophet out.
    /// </summary>
    /// <returns>Them, or null while there is nobody.</returns>
    Person? Stranger();

    /// <summary>
    /// Shows where a way of earning reputation is worked on.
    /// </summary>
    /// <param name="lead">Where it leads.</param>
    void Follow(Lead lead);
}

/// <inheritdoc />
internal sealed class Guide(IGameSession session, IAttention attention, IMissionBoard board, ICrowds crowds, IRecruiting recruiting, ITimetable timetable) : IGuide
{
    /// <inheritdoc />
    public Person? Stranger()
    {
        Vector2 from = session.State.Prophet.Position;
        return session.State.People
            .Where(person => !person.IsProphet && !person.IsFollower && !person.Known && person.Mission == 0 && crowds.Visible(person) && recruiting.Reluctance(person) is null
                && timetable.Occupied(person, session.State.Minutes) is null
                && !session.State.People.Any(other => other.Subject == person.Id))
            .MinBy(person => person.Position.DistanceSquaredTo(from));
    }

    /// <inheritdoc />
    public void Follow(Lead lead)
    {
        // Closed first, or a plan being made would take whoever is shown as its target.
        attention.Close();
        if (lead.Plan is MissionKind mission)
        {
            attention.Prepare(mission, -1, board.Suggest(mission));
        }
        else if (Sought(lead) is Person person)
        {
            attention.PickPerson(person.Id);
            attention.Watch(person.Id);
        }
        else if (lead.Page != PageKind.None)
        {
            attention.Toggle(lead.Page);
        }
    }

    // Of a kind of person, one who would listen, and of those the one furthest along.
    private Person? Sought(Lead lead)
        => lead.Role is Role role ? Likeliest(person => person.Role == role)
            : lead.Heads.Count > 0 ? Likeliest(person => person.Owns >= 0 && lead.Heads.Contains(session.Town.Sites[person.Owns].Kind))
            : lead.Prospect ? Likeliest(person => person.Known && recruiting.Reluctance(person) is null)
            : lead.Stranger ? Stranger() : null;

    private Person? Likeliest(Func<Person, bool> wanted)
        => session.State.People
            .Where(person => !person.IsFollower && !person.Gone && wanted(person))
            .OrderByDescending(person => recruiting.Reluctance(person) is null)
            // Somebody already taken to the prophet is not dropped for being asleep or at work.
            .ThenByDescending(person => person.Confidence >= recruiting.Fondness)
            .ThenByDescending(person => timetable.Occupied(person, session.State.Minutes) is null)
            .ThenByDescending(person => person.Confidence)
            .ThenByDescending(person => person.Known)
            .FirstOrDefault();
}
