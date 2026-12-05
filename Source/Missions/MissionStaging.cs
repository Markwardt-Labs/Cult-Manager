namespace Markwardt.CultManager;

/// <summary>
/// Says how those on a mission arrange themselves where it is done.
/// </summary>
internal interface IMissionStaging
{
    /// <summary>
    /// Gets everybody's part.
    /// </summary>
    /// <param name="mission">The mission.</param>
    /// <returns>The part of each member and guest.</returns>
    IReadOnlyDictionary<int, Station> Arrange(Mission mission);

    /// <summary>
    /// Gets who leads.
    /// </summary>
    /// <param name="mission">The mission.</param>
    /// <returns>The prophet if they are in it, otherwise the first trusted member.</returns>
    Person Leader(Mission mission);
}

/// <inheritdoc />
internal sealed class MissionStaging(IGameSession session, IMissionCatalog catalog, IFormations formations, ISpots spots, IBattlefield battlefield) : IMissionStaging
{
    /// <inheritdoc />
    public Person Leader(Mission mission)
    {
        List<Person> team = [.. mission.Members.Select(id => session.State.People[id])];
        return team.FirstOrDefault(person => person.IsProphet) ?? team.FirstOrDefault(person => person.Rank >= Rank.Acolyte) ?? team[0];
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, Station> Arrange(Mission mission)
    {
        Dictionary<int, Station> parts = [];
        if (mission.Members.Count == 0 || mission.Site < 0)
        {
            return parts;
        }

        Site site = session.Town.Sites[mission.Site];
        int leader = Leader(mission).Id;
        List<int> team = [leader, .. mission.Members.Where(id => id != leader)];
        bool open = site.Type.Outdoor;
        if (catalog.Get(mission.Kind).Fight)
        {
            for (int i = 0; i < mission.Members.Count; i++)
            {
                parts[mission.Members[i]] = new(new(battlefield.Line(site.Id, i), Facing.NorthEast), Pose.None, !open);
            }

            return parts;
        }

        if (!open && mission.Kind is not (MissionKind.Curse or MissionKind.Election or MissionKind.Smuggling))
        {
            // Done indoors, where the room places them.
            foreach (int id in team.Concat(mission.Guests))
            {
                parts[id] = new(new(site.Entrance.Center, Facing.SouthWest), Indoors(mission.Kind, id == leader, mission.Guests.Contains(id)), false);
            }

            return parts;
        }

        Vector2 grounds = spots.Grounds(site);
        List<Vector2> taken = [];
        switch (mission.Kind)
        {
            case MissionKind.Vigil or MissionKind.Offering or MissionKind.MidnightRite or MissionKind.FinalRite or MissionKind.Curse:
                {
                    List<int> all = [.. team, .. mission.Guests];
                    Take(all, formations.Ring(grounds, all.Count, taken), id => id == leader || mission.Kind == MissionKind.Curse ? Pose.Cheer : Pose.Pray);
                    break;
                }

            case MissionKind.Meeting or MissionKind.Rally:
                {
                    bool rally = mission.Kind == MissionKind.Rally;
                    Vector2 speaker = formations.Claim(grounds, taken);
                    parts[leader] = new(new(speaker, Facing.SouthEast), rally ? Pose.Cheer : Pose.Talk, !open);
                    // Helpers stand behind the speaker, looking out with them.
                    Take(team.Skip(1).ToList(), formations.Line(speaker - (Facing.SouthEast.Step * 1.2f), Facing.SouthEast, team.Count - 1, taken), _ => rally ? Pose.Cheer : Pose.None);
                    Take(mission.Guests, formations.Rows(speaker, Facing.SouthEast, mission.Guests.Count, taken), _ => Pose.None);
                    break;
                }

            case MissionKind.Election or MissionKind.Collection:
                Take(team, formations.Line(grounds, Facing.SouthWest, team.Count, taken), _ => Pose.Offer);
                break;
            default:
                // Working side by side at what stands before them.
                Take(team, formations.Line(grounds, Facing.NorthEast, team.Count, taken), _ => mission.Kind == MissionKind.RaiseBillboard ? Pose.Hammer : Pose.Work);
                break;
        }

        return parts;

        void Take(List<int> ids, List<Place> places, Func<int, Pose> pose)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                parts[ids[i]] = new(places[i], pose(ids[i]), !open);
            }
        }
    }

    private Pose Indoors(MissionKind kind, bool leading, bool guest)
        => kind switch
        {
            MissionKind.Meeting => leading ? Pose.Talk : Pose.None,
            MissionKind.Vigil or MissionKind.Offering or MissionKind.MidnightRite or MissionKind.FinalRite => leading ? Pose.Cheer : Pose.Pray,
            MissionKind.Collection => Pose.Offer,
            MissionKind.Bail or MissionKind.Blackmail or MissionKind.Racket => leading && !guest ? Pose.Talk : Pose.None,
            MissionKind.Burglary or MissionKind.Smuggling or MissionKind.StealCodex => Pose.Search,
            _ => Pose.Work,
        };
}
