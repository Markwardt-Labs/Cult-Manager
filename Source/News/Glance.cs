namespace Markwardt.CultManager;

/// <summary>
/// Takes the player from a line of news to whoever or wherever it is about.
/// </summary>
internal interface IGlance
{
    /// <summary>
    /// Tells whether a line points at somebody or somewhere that can still be looked at.
    /// </summary>
    /// <param name="entry">The line.</param>
    /// <returns>Whether it does.</returns>
    bool Leads(JournalEntry entry);

    /// <summary>
    /// Shows whoever or wherever a line is about and moves the camera there.
    /// </summary>
    /// <param name="entry">The line.</param>
    void Follow(JournalEntry entry);
}

/// <inheritdoc />
internal sealed class Glance(IGameSession session, IAttention attention, IBattlefield battlefield) : IGlance
{
    /// <inheritdoc />
    public bool Leads(JournalEntry entry)
        => Somebody(entry) is not null || Somewhere(entry) is not null;

    /// <inheritdoc />
    public void Follow(JournalEntry entry)
    {
        if (Somebody(entry) is Person person)
        {
            // Closed first, or a plan being made would take them as its target.
            attention.Close();
            attention.PickPerson(person.Id);
            attention.Watch(person.Id);
        }
        else if (Somewhere(entry) is Site site)
        {
            attention.Close();
            attention.PickSite(site.Id);
            // News of the cult's home is looked into, unless there is a fight at its door.
            if (!site.Type.Outdoor && site.Id == session.Town.Base(session.State.Cult.SanctumLevel).Id && battlefield.Current?.Site != site.Id)
            {
                attention.WatchHome();
            }
            else
            {
                attention.Watch(site.Entrance.Center);
            }
        }
    }

    private Person? Somebody(JournalEntry entry)
        => entry.Person >= 0 && entry.Person < session.State.People.Count && !session.State.People[entry.Person].Gone ? session.State.People[entry.Person] : null;

    private Site? Somewhere(JournalEntry entry)
        => entry.Site >= 0 && entry.Site < session.Town.Sites.Count ? session.Town.Sites[entry.Site] : null;
}
