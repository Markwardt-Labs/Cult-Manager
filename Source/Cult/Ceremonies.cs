namespace Markwardt.CultManager;

/// <summary>
/// Tells where something is being observed, so that the place can be dressed for it.
/// </summary>
internal interface ICeremonies
{
    /// <summary>
    /// Gets every place where something is under way, with the weightiest thing there.
    /// </summary>
    /// <returns>What is held, by place.</returns>
    IReadOnlyDictionary<int, Ceremony> Current();
}

/// <inheritdoc />
internal sealed class Ceremonies(IGameSession session) : ICeremonies
{
    /// <inheritdoc />
    public IReadOnlyDictionary<int, Ceremony> Current()
    {
        GameState state = session.State;
        Dictionary<int, Ceremony> held = [];
        foreach (Mission mission in state.Missions.Where(mission => mission.Phase == MissionPhase.Working))
        {
            Hold(mission.Site, mission.Kind switch
            {
                MissionKind.Meeting or MissionKind.Collection => Ceremony.Meeting,
                MissionKind.Vigil => Ceremony.Rite,
                MissionKind.Offering or MissionKind.MidnightRite or MissionKind.FinalRite => Ceremony.Dark,
                _ => Ceremony.None,
            });
        }

        foreach (Person person in state.People.Where(person => !person.Gone && person.Mission == 0 && !person.IsMoving && person.At >= 0))
        {
            // Rites are under way once both have arrived and face each other.
            if (person.Doing == DutyKind.Rite && person.Partner is int subject && state.People[subject] is { Attending: true } guest && guest.At == person.At)
            {
                Hold(person.At, Ceremony.Rite);
            }
            else if (person.IsFollower && person.Activity == Activity.Gathering)
            {
                Hold(person.At, Ceremony.Gathering);
            }
        }

        return held;

        void Hold(int site, Ceremony ceremony)
        {
            if (ceremony > held.GetValueOrDefault(site))
            {
                held[site] = ceremony;
            }
        }
    }
}
