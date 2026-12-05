namespace Markwardt.CultManager;

/// <summary>
/// Knows the floors and rooms of every kind of building. Each is as large as the lot it stands on, except the
/// cult's own house, which is as large as the house standing on its lot just then.
/// </summary>
internal interface IBuildingLayouts
{
    /// <summary>
    /// Gets the layout of a building.
    /// </summary>
    /// <param name="type">The kind of building.</param>
    /// <param name="sanctum">The rung of the prophet's homes, which sizes the cult's own house.</param>
    /// <returns>The layout.</returns>
    BuildingLayout Of(SiteType type, int sanctum);
}

/// <inheritdoc />
internal sealed class BuildingLayouts : IBuildingLayouts
{
    /// <inheritdoc />
    public BuildingLayout Of(SiteType type, int sanctum)
        => type.Kind switch
        {
            SiteKind.House1 => Plan(
                type,
                [Hub(RoomUse.Living, 0, 3, 5, 3), Off(RoomUse.Bedroom, 0, 0, 2, 3, beds: 1), Off(RoomUse.Bedroom, 2, 0, 2, 3, beds: 1), Off(RoomUse.Bedroom, 4, 0, 3, 3, beds: 1), Off(RoomUse.Kitchen, 5, 3, 2, 3)]),
            SiteKind.House2 => Plan(
                type,
                [Hub(RoomUse.Living, 0, 3, 6, 3), Off(RoomUse.Kitchen, 0, 0, 3, 3), Off(RoomUse.Washroom, 3, 0, 3, 3)],
                [Hub(RoomUse.Lobby, 0, 3, 6, 3), Off(RoomUse.Bedroom, 0, 0, 3, 3, beds: 2), Off(RoomUse.Bedroom, 3, 0, 3, 3, beds: 2)]) with
            { Stairs = new(4, 3) },
            SiteKind.House3 => Plan(
                type,
                [Hub(RoomUse.Living, 0, 3, 6, 2), Off(RoomUse.Bedroom, 0, 0, 2, 3, beds: 1), Off(RoomUse.Bedroom, 2, 0, 2, 3, beds: 1), Off(RoomUse.Kitchen, 4, 0, 2, 3)]),
            SiteKind.House4 => Plan(
                type,
                [Hub(RoomUse.Living, 3, 3, 5, 3), Off(RoomUse.Bedroom, 3, 0, 2, 3, beds: 1), Off(RoomUse.Bedroom, 5, 0, 3, 3, beds: 2), Off(RoomUse.Kitchen, 0, 3, 3, 3), Off(RoomUse.Workshop, 0, 0, 3, 3, via: 3)]),
            SiteKind.Tent => Plan(
                type,
                [Hub(RoomUse.Camp, 0, 0, 3, 3) with { Beds = 1 }]),
            SiteKind.Trailer => Plan(
                type,
                [Hub(RoomUse.Living, 0, 0, 4, 4), Off(RoomUse.Bedroom, 4, 0, 2, 4, beds: 2)]),
            SiteKind.Mansion => Plan(
                type,
                [Hub(RoomUse.Lobby, 4, 0, 4, 9), Off(RoomUse.Living, 0, 0, 4, 5), Off(RoomUse.Stacks, 0, 5, 4, 4), Off(RoomUse.Kitchen, 8, 0, 4, 4), Off(RoomUse.Reading, 8, 4, 4, 5)],
                [Hub(RoomUse.Lobby, 4, 0, 4, 9), Off(RoomUse.Bedroom, 0, 0, 4, 4, beds: 1), Off(RoomUse.Bedroom, 0, 4, 4, 5, beds: 1), Off(RoomUse.Bedroom, 8, 0, 4, 4, beds: 1), Off(RoomUse.Bedroom, 8, 4, 4, 5, beds: 1)]) with
            { Stairs = new(5, 0) },
            SiteKind.Cafe => Plan(
                type,
                [Hub(RoomUse.Dining, 0, 2, 8, 5), Off(RoomUse.Kitchen, 0, 0, 5, 2), Off(RoomUse.Store, 5, 0, 3, 2)]),
            SiteKind.BurgerBar => Plan(
                type,
                [Hub(RoomUse.Dining, 0, 2, 9, 5), Off(RoomUse.Kitchen, 0, 0, 6, 2), Off(RoomUse.Store, 6, 0, 3, 2)]),
            SiteKind.Cinema => Plan(
                type,
                [Hub(RoomUse.Counters, 0, 6, 12, 3), Off(RoomUse.Screen, 0, 0, 8, 6), Off(RoomUse.Office, 8, 0, 4, 6)]),
            SiteKind.Gym => Plan(
                type,
                [Hub(RoomUse.Counters, 0, 5, 10, 3), Off(RoomUse.Weights, 0, 0, 7, 5, open: true), Off(RoomUse.Lockers, 7, 0, 3, 5)]),
            SiteKind.Apartments => Apartments(type),
            SiteKind.Motel => Motel(type),
            SiteKind.Diner => Plan(
                type,
                [Hub(RoomUse.Dining, 0, 2, 10, 5), Off(RoomUse.Kitchen, 0, 0, 6, 2), Off(RoomUse.Store, 6, 0, 4, 2)]),
            SiteKind.Supermarket => Plan(
                type,
                [Hub(RoomUse.Market, 0, 3, 16, 9), Off(RoomUse.Racks, 0, 0, 10, 3), Off(RoomUse.Office, 10, 0, 6, 3)]),
            SiteKind.GasStation => Plan(
                type,
                [Hub(RoomUse.Shop, 0, 3, 10, 5), Off(RoomUse.Store, 0, 0, 6, 3), Off(RoomUse.Office, 6, 0, 4, 3)]),
            SiteKind.Bar => Plan(
                type,
                [Hub(RoomUse.Barroom, 0, 2, 8, 5), Off(RoomUse.Store, 0, 0, 4, 2), Off(RoomUse.Office, 4, 0, 4, 2)]),
            SiteKind.Laundromat => Plan(
                type,
                [Hub(RoomUse.Laundry, 0, 2, 8, 5), Off(RoomUse.Store, 0, 0, 5, 2), Off(RoomUse.Office, 5, 0, 3, 2)]),
            SiteKind.PawnShop => Plan(
                type,
                [Hub(RoomUse.Shop, 0, 3, 7, 4), Off(RoomUse.Lobby, 4, 0, 3, 3, open: true), Off(RoomUse.Store, 0, 0, 4, 3)],
                [Hub(RoomUse.Lobby, 4, 0, 3, 3), Off(RoomUse.Office, 0, 0, 4, 3), Off(RoomUse.Store, 0, 3, 7, 4)]) with
            { Stairs = new(4, 0) },
            SiteKind.Hardware => Plan(
                type,
                [Hub(RoomUse.Shop, 0, 3, 10, 5), Off(RoomUse.Workshop, 0, 0, 5, 3), Off(RoomUse.Store, 5, 0, 5, 3)]),
            SiteKind.Convenience => Plan(
                type,
                [Hub(RoomUse.Shop, 0, 2, 8, 5), Off(RoomUse.Store, 0, 0, 8, 2)]),
            SiteKind.Bank => Plan(
                type,
                [Hub(RoomUse.Counters, 0, 4, 10, 5), Off(RoomUse.Office, 0, 0, 3, 4), Off(RoomUse.Office, 3, 0, 3, 4), Off(RoomUse.Vault, 6, 0, 4, 4)]),
            SiteKind.PrintShop => Plan(
                type,
                [Hub(RoomUse.Counters, 0, 3, 8, 4), Off(RoomUse.Press, 0, 0, 5, 3), Off(RoomUse.Store, 5, 0, 3, 3)]),
            SiteKind.AutoShop => Plan(
                type,
                [Hub(RoomUse.Waiting, 0, 3, 4, 5), Off(RoomUse.Store, 0, 0, 4, 3), Off(RoomUse.Garage, 4, 0, 8, 8, open: true)]),
            SiteKind.Nightclub => Plan(
                type,
                [Hub(RoomUse.Dance, 0, 3, 10, 6), Off(RoomUse.Servery, 0, 0, 6, 3, open: true), Off(RoomUse.Office, 6, 0, 4, 3)]),
            SiteKind.TownHall => Plan(
                type,
                [Hub(RoomUse.Lobby, 4, 3, 6, 7), Off(RoomUse.Office, 4, 0, 6, 3), Off(RoomUse.Office, 0, 0, 4, 5), Off(RoomUse.Store, 0, 5, 4, 5), Off(RoomUse.Waiting, 10, 0, 4, 10)],
                [Hub(RoomUse.Lobby, 4, 3, 6, 7), Off(RoomUse.Chief, 4, 0, 6, 3), Off(RoomUse.Council, 0, 0, 4, 10), Off(RoomUse.Office, 10, 0, 4, 5), Off(RoomUse.Office, 10, 5, 4, 5)]) with
            { Stairs = new(5, 6) },
            SiteKind.PoliceStation => Plan(
                type,
                [Hub(RoomUse.Counters, 0, 5, 12, 5), Off(RoomUse.Office, 0, 0, 7, 5), new() { Area = new(7, 0, 5, 5), Use = RoomUse.Cells, Via = -1 }],
                [Hub(RoomUse.Lobby, 0, 5, 12, 5), Off(RoomUse.Chief, 0, 0, 5, 5), Off(RoomUse.Lockers, 5, 0, 7, 5)]) with
            { Stairs = new(0, 5) },
            SiteKind.FireStation => Plan(
                type,
                [Hub(RoomUse.Lobby, 0, 3, 3, 6), Off(RoomUse.Store, 0, 0, 3, 3), Off(RoomUse.Bay, 3, 0, 9, 9)],
                [Hub(RoomUse.Lobby, 0, 3, 3, 6), Off(RoomUse.Lockers, 0, 0, 3, 3), Off(RoomUse.Bunks, 3, 0, 9, 5), Off(RoomUse.Mess, 3, 5, 9, 4)]) with
            { Stairs = new(0, 3) },
            SiteKind.Church => Plan(
                type,
                [Hub(RoomUse.Lobby, 0, 10, 9, 3), Off(RoomUse.Sanctuary, 0, 0, 7, 10, open: true), Off(RoomUse.Office, 7, 0, 2, 5, via: 1), Off(RoomUse.Store, 7, 5, 2, 5)]),
            SiteKind.School => Plan(
                type,
                [
                    Hub(RoomUse.Corridor, 0, 4, 18, 2), Off(RoomUse.Lobby, 7, 6, 4, 4, open: true), Off(RoomUse.Classroom, 0, 0, 6, 4), Off(RoomUse.Classroom, 6, 0, 6, 4),
                    Off(RoomUse.Classroom, 12, 0, 6, 4), Off(RoomUse.Office, 0, 6, 7, 4), Off(RoomUse.Stacks, 11, 6, 7, 4),
                ],
                [
                    Hub(RoomUse.Corridor, 0, 4, 18, 2), Off(RoomUse.Lobby, 7, 6, 4, 4, open: true), Off(RoomUse.Classroom, 0, 0, 6, 4), Off(RoomUse.Reading, 6, 0, 6, 4),
                    Off(RoomUse.Classroom, 12, 0, 6, 4), Off(RoomUse.Classroom, 0, 6, 7, 4), Off(RoomUse.Mess, 11, 6, 7, 4),
                ]) with
            { Stairs = new(9, 6) },
            SiteKind.Library => Plan(
                type,
                [Hub(RoomUse.Reading, 0, 3, 11, 6), Off(RoomUse.Stacks, 0, 0, 7, 3), Off(RoomUse.Office, 7, 0, 4, 3)]),
            SiteKind.Clinic => Plan(
                type,
                [Hub(RoomUse.Waiting, 0, 4, 11, 4), Off(RoomUse.Exam, 0, 0, 5, 4), Off(RoomUse.Exam, 5, 0, 6, 4)],
                [Hub(RoomUse.Lobby, 0, 4, 11, 4), Off(RoomUse.Ward, 0, 0, 5, 4), Off(RoomUse.Ward, 5, 0, 6, 4)]) with
            { Stairs = new(9, 4) },
            SiteKind.PostOffice => Plan(
                type,
                [Hub(RoomUse.Counters, 0, 3, 9, 4), Off(RoomUse.Sorting, 0, 0, 6, 3), Off(RoomUse.Store, 6, 0, 3, 3)]),
            SiteKind.RadioStation => Plan(
                type,
                [Hub(RoomUse.Waiting, 0, 4, 10, 4), Off(RoomUse.Studio, 0, 0, 6, 4), Off(RoomUse.Office, 6, 0, 4, 4)]),
            SiteKind.Newspaper => Plan(
                type,
                [Hub(RoomUse.Waiting, 0, 4, 10, 4), Off(RoomUse.Press, 0, 0, 6, 4), Off(RoomUse.Store, 6, 0, 4, 4)],
                [Hub(RoomUse.Office, 0, 4, 10, 4), Off(RoomUse.Chief, 0, 0, 4, 4), Off(RoomUse.Office, 4, 0, 6, 4)]) with
            { Stairs = new(8, 4) },
            SiteKind.Warehouse => Plan(
                type,
                [Hub(RoomUse.Office, 0, 6, 5, 5), Off(RoomUse.Mess, 0, 0, 5, 6), Off(RoomUse.Racks, 5, 0, 11, 11)]),
            SiteKind.Factory => Plan(
                type,
                [Hub(RoomUse.Lockers, 0, 8, 5, 4), Off(RoomUse.Mess, 0, 4, 5, 4), Off(RoomUse.Office, 0, 0, 5, 4, via: 1), Off(RoomUse.Machines, 5, 0, 11, 12)]),
            _ => Sanctum(type, sanctum),
        };

    // Flats along the back and the front of a passage, the stairs and the way in between the front two.
    private BuildingLayout Apartments(SiteType type)
        => Plan(
            type,
            [.. Enumerable.Range(0, 4).Select(_ => (IReadOnlyList<RoomDraft>)
            [
                Hub(RoomUse.Corridor, 0, 3, 12, 2), Off(RoomUse.Lobby, 4, 5, 4, 3, open: true), Off(RoomUse.Flat, 0, 0, 4, 3, beds: 1), Off(RoomUse.Flat, 4, 0, 4, 3, beds: 1),
                Off(RoomUse.Flat, 8, 0, 4, 3, beds: 1), Off(RoomUse.Flat, 0, 5, 4, 3, beds: 1), Off(RoomUse.Flat, 8, 5, 4, 3, beds: 1),
            ])]) with
        { Stairs = new(6, 5), Reserved = new(1, 3) };

    // The office and the rooms along the back, the walk in front of them and the stairs at the far end.
    private BuildingLayout Motel(SiteType type)
        => Plan(
            type,
            [
                Hub(RoomUse.Corridor, 0, 4, 16, 2), Off(RoomUse.Office, 0, 0, 3, 4), Off(RoomUse.Unit, 3, 0, 3, 4, beds: 1), Off(RoomUse.Unit, 6, 0, 3, 4, beds: 1),
                Off(RoomUse.Unit, 9, 0, 2, 4, beds: 1), Off(RoomUse.Unit, 11, 0, 2, 4, beds: 1), Off(RoomUse.Lobby, 13, 0, 3, 4, open: true),
            ],
            [
                Hub(RoomUse.Corridor, 0, 4, 16, 2), Off(RoomUse.Unit, 0, 0, 3, 4, beds: 1), Off(RoomUse.Unit, 3, 0, 3, 4, beds: 1), Off(RoomUse.Unit, 6, 0, 3, 4, beds: 1),
                Off(RoomUse.Unit, 9, 0, 2, 4, beds: 1), Off(RoomUse.Unit, 11, 0, 2, 4, beds: 1), Off(RoomUse.Lobby, 13, 0, 3, 4, open: true),
            ]) with
        { Stairs = new(13, 0), Reserved = new(0, 3) };

    // The main hall is always the first room of the ground floor.
    private BuildingLayout Sanctum(SiteType type, int sanctum)
        => sanctum switch
        {
            <= 3 => Sized(8, 7, 3,
                [Hub(RoomUse.Sanctum, 0, 0, 6, 7), Off(RoomUse.Dorm, 6, 0, 2, 4), Off(RoomUse.Store, 6, 4, 2, 3)]),
            4 => Sized(10, 9, 3,
                [Hub(RoomUse.Sanctum, 0, 0, 7, 9), Off(RoomUse.Kitchen, 7, 0, 3, 4), Off(RoomUse.Stacks, 7, 4, 3, 5)],
                [Hub(RoomUse.Lobby, 3, 0, 4, 9), Off(RoomUse.Dorm, 0, 0, 3, 9), Off(RoomUse.Dorm, 7, 0, 3, 9)]) with
            { Stairs = new(5, 0) },
            5 => Sized(type.Width, 12, type.Door,
                [Hub(RoomUse.Sanctum, 3, 0, 8, 12), Off(RoomUse.Dorm, 0, 0, 3, 12), Off(RoomUse.Workshop, 11, 0, 3, 6), Off(RoomUse.Kitchen, 11, 6, 3, 6)],
                [Hub(RoomUse.Lobby, 3, 0, 8, 12), Off(RoomUse.Dorm, 0, 0, 3, 6), Off(RoomUse.Dorm, 0, 6, 3, 6), Off(RoomUse.Stacks, 11, 0, 3, 6), Off(RoomUse.Ritual, 11, 6, 3, 6)]) with
            { Stairs = new(9, 0) },
            _ => Sized(type.Width, type.Depth, type.Door,
                [Hub(RoomUse.Sanctum, 3, 0, 8, 14), Off(RoomUse.Ritual, 0, 0, 3, 7), Off(RoomUse.Stacks, 0, 7, 3, 7), Off(RoomUse.Workshop, 11, 0, 3, 7), Off(RoomUse.Kitchen, 11, 7, 3, 7)],
                [Hub(RoomUse.Lobby, 3, 0, 8, 14), Off(RoomUse.Dorm, 0, 0, 3, 7), Off(RoomUse.Dorm, 0, 7, 3, 7), Off(RoomUse.Dorm, 11, 0, 3, 7), Off(RoomUse.Dorm, 11, 7, 3, 7)],
                [Hub(RoomUse.Ritual, 3, 0, 8, 14), Off(RoomUse.Stacks, 0, 0, 3, 14), Off(RoomUse.Store, 11, 0, 3, 14)]) with
            { Stairs = new(9, 0) },
        };

    private BuildingLayout Plan(SiteType type, params IReadOnlyList<RoomDraft>[] floors)
        => new() { Width = type.Width, Depth = type.Depth, Door = type.Door, Floors = floors };

    private BuildingLayout Sized(int width, int depth, int door, params IReadOnlyList<RoomDraft>[] floors)
        => new() { Width = width, Depth = depth, Door = door, Floors = floors };

    private RoomDraft Hub(RoomUse use, int x, int y, int width, int depth)
        => new() { Area = new(x, y, width, depth), Use = use, Via = -1 };

    private RoomDraft Off(RoomUse use, int x, int y, int width, int depth, int via = 0, bool open = false, int beds = 0)
        => new() { Area = new(x, y, width, depth), Use = use, Via = via, Open = open, Beds = beds };
}
