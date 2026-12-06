namespace Markwardt.CultManager;

/// <summary>
/// Builds the rooms the cult fits onto its home as an annex on the east side of every floor.
/// </summary>
internal interface IHomeAnnexes
{
    /// <summary>
    /// Gets what a fitted room is inside, or null if it adds no room to the house.
    /// </summary>
    /// <param name="upgrade">The room.</param>
    /// <returns>What the new room is for.</returns>
    RoomUse? Room(Upgrade upgrade);

    /// <summary>
    /// Adds a room to the house for each upgrade that has one. The rooms already there keep their places and numbers.
    /// </summary>
    /// <param name="layout">The house as its rung made it.</param>
    /// <param name="upgrades">The rooms fitted.</param>
    /// <returns>The house with its annex, or the house as it was if there is nothing to add.</returns>
    BuildingLayout Add(BuildingLayout layout, IReadOnlyCollection<Upgrade> upgrades);
}

/// <inheritdoc />
internal sealed class HomeAnnexes(ISanctumCatalog sanctums) : IHomeAnnexes
{
    private readonly int wing = 8;
    private readonly int least = 6;

    /// <inheritdoc />
    public RoomUse? Room(Upgrade upgrade)
        => upgrade switch
        {
            Upgrade.PrintingPress => RoomUse.Press,
            Upgrade.Pantry => RoomUse.Store,
            Upgrade.Dormitory => RoomUse.Dorm,
            Upgrade.Safehouse => RoomUse.Vault,
            Upgrade.RitualChamber => RoomUse.Ritual,
            Upgrade.Armory => RoomUse.Racks,
            Upgrade.BroadcastBooth => RoomUse.Studio,
            Upgrade.Infirmary => RoomUse.Ward,
            _ => null,
        };

    /// <inheritdoc />
    public BuildingLayout Add(BuildingLayout layout, IReadOnlyCollection<Upgrade> upgrades)
    {
        List<RoomUse> uses = [.. sanctums.Upgrades.Where(upgrade => upgrades.Contains(upgrade.Upgrade)).Select(upgrade => Room(upgrade.Upgrade)).OfType<RoomUse>()];
        if (uses.Count == 0)
        {
            return layout;
        }

        int perWing = Math.Max(1, layout.Depth / least);
        int wings = (uses.Count + perWing - 1) / perWing;
        List<IReadOnlyList<RoomDraft>> floors = [];
        for (int level = 0; level < layout.Floors.Count; level++)
        {
            List<RoomDraft> rooms = [.. layout.Floors[level]];
            for (int column = 0; column < wings; column++)
            {
                int x = layout.Width + (column * wing);
                List<RoomUse> here = level == 0 ? [.. uses.Skip(column * perWing).Take(perWing)] : [RoomUse.Lounge];
                for (int row = 0; row < here.Count; row++)
                {
                    int top = layout.Depth * row / here.Count;
                    int bottom = layout.Depth * (row + 1) / here.Count;
                    Rect2I area = new(x, top, wing, bottom - top);
                    rooms.Add(new() { Area = area, Use = here[row], Via = Touching(rooms, area) });
                }
            }

            floors.Add(rooms);
        }

        return layout with { Width = layout.Width + (wings * wing), Floors = floors };
    }

    private int Touching(List<RoomDraft> rooms, Rect2I area)
        => Enumerable.Range(0, rooms.Count).MaxBy(index => Contact(rooms[index].Area, area));

    private int Contact(Rect2I room, Rect2I other)
    {
        int across = Math.Max(0, Math.Min(room.End.Y, other.End.Y) - Math.Max(room.Position.Y, other.Position.Y));
        int along = Math.Max(0, Math.Min(room.End.X, other.End.X) - Math.Max(room.Position.X, other.Position.X));
        return (room.End.X == other.Position.X || other.End.X == room.Position.X ? across : 0) + (room.End.Y == other.Position.Y || other.End.Y == room.Position.Y ? along : 0);
    }
}
