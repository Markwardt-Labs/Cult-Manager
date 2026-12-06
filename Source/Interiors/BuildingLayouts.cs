namespace Markwardt.CultManager;

/// <summary>
/// Knows the floors and rooms of every kind of building. They are drawn to the scale of what the building is, a
/// cell to about a metre, and so are far larger inside than the lot it takes up in the town.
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
                18,
                13,
                4,
                [
                    Hub(RoomUse.Living, 0, 7, 10, 6), Off(RoomUse.Corridor, 0, 5, 12, 2, open: true), Off(RoomUse.Bedroom, 0, 0, 5, 5, via: 1, doubles: 1),
                    Off(RoomUse.Bedroom, 5, 0, 4, 5, via: 1, beds: 2), Off(RoomUse.Washroom, 9, 0, 3, 5, via: 1), Off(RoomUse.DiningRoom, 10, 7, 8, 6),
                    Off(RoomUse.Kitchen, 12, 0, 6, 7, via: 5),
                ]),
            SiteKind.House2 => Plan(
                14,
                12,
                3,
                [
                    Hub(RoomUse.Living, 0, 6, 8, 6), Off(RoomUse.DiningRoom, 8, 6, 6, 6, open: true), Off(RoomUse.Kitchen, 8, 0, 6, 6, via: 1),
                    Off(RoomUse.Study, 0, 0, 5, 6), Off(RoomUse.Utility, 5, 0, 3, 6),
                ],
                [
                    Hub(RoomUse.Lobby, 0, 6, 9, 6), Off(RoomUse.Bedroom, 0, 0, 5, 6, doubles: 1), Off(RoomUse.Washroom, 5, 0, 4, 6),
                    Off(RoomUse.Bedroom, 9, 0, 5, 6, via: 4, doubles: 1), Off(RoomUse.Bedroom, 9, 6, 5, 6, beds: 2),
                ]) with
            { Stairs = new(6, 7) },
            SiteKind.House3 => Plan(
                14,
                11,
                3,
                [
                    Hub(RoomUse.Living, 0, 6, 8, 5), Off(RoomUse.Kitchen, 8, 6, 6, 5), Off(RoomUse.Bedroom, 0, 0, 5, 6, doubles: 1),
                    Off(RoomUse.Bedroom, 5, 0, 5, 6, beds: 2), Off(RoomUse.Washroom, 10, 0, 4, 6, via: 1),
                ]),
            SiteKind.House4 => Plan(
                20,
                12,
                9,
                [
                    Hub(RoomUse.Living, 5, 6, 9, 6), Off(RoomUse.Corridor, 0, 4, 20, 2, open: true), Off(RoomUse.Kitchen, 14, 6, 6, 6),
                    Off(RoomUse.Workshop, 0, 6, 5, 6), Off(RoomUse.Bedroom, 0, 0, 6, 4, via: 1, doubles: 1), Off(RoomUse.Bedroom, 6, 0, 6, 4, via: 1, beds: 2),
                    Off(RoomUse.Washroom, 12, 0, 3, 4, via: 1), Off(RoomUse.Bedroom, 15, 0, 5, 4, via: 1, beds: 2),
                ]),
            SiteKind.Tent => Plan(
                4,
                4,
                1,
                [Hub(RoomUse.Camp, 0, 0, 4, 4) with { Beds = 1 }]),
            SiteKind.Trailer => Plan(
                14,
                5,
                6,
                [Hub(RoomUse.Living, 4, 0, 5, 5), Off(RoomUse.Bedroom, 0, 0, 4, 5, doubles: 1), Off(RoomUse.Kitchen, 9, 0, 3, 5, open: true), Off(RoomUse.Washroom, 12, 0, 2, 5, via: 2)]),
            SiteKind.Mansion => Mansion(),
            SiteKind.Apartments => Apartments(),
            SiteKind.Motel => Motel(),
            SiteKind.Cafe => Plan(
                16,
                12,
                7,
                [Hub(RoomUse.Dining, 0, 4, 16, 8), Off(RoomUse.Kitchen, 0, 0, 8, 4), Off(RoomUse.Store, 8, 0, 4, 4), Off(RoomUse.Restroom, 12, 0, 4, 4)]),
            SiteKind.BurgerBar => Plan(
                20,
                14,
                9,
                [Hub(RoomUse.Dining, 0, 4, 20, 10), Off(RoomUse.Kitchen, 0, 0, 11, 4), Off(RoomUse.Store, 11, 0, 5, 4), Off(RoomUse.Restroom, 16, 0, 4, 4)]),
            SiteKind.Diner => Plan(
                20,
                14,
                8,
                [Hub(RoomUse.Dining, 0, 4, 20, 10), Off(RoomUse.Kitchen, 0, 0, 10, 4), Off(RoomUse.Store, 10, 0, 5, 4), Off(RoomUse.Restroom, 15, 0, 5, 4)]),
            SiteKind.Cinema => Plan(
                30,
                24,
                14,
                [
                    Hub(RoomUse.Foyer, 0, 15, 30, 9), Off(RoomUse.Screen, 0, 0, 13, 15), Off(RoomUse.Screen, 13, 0, 11, 15),
                    Off(RoomUse.Restroom, 24, 7, 6, 8), Off(RoomUse.Office, 24, 0, 6, 7, via: 3),
                ]),
            SiteKind.Gym => Plan(
                26,
                18,
                12,
                [
                    Hub(RoomUse.Counters, 0, 12, 26, 6), Off(RoomUse.Weights, 0, 0, 12, 12, open: true), Off(RoomUse.Cardio, 12, 0, 8, 12, open: true),
                    Off(RoomUse.Lockers, 20, 5, 6, 7), Off(RoomUse.Washroom, 20, 0, 6, 5, via: 3),
                ]),
            SiteKind.Supermarket => Plan(
                34,
                24,
                14,
                [
                    Hub(RoomUse.Market, 0, 6, 26, 18), Off(RoomUse.Grocery, 26, 6, 8, 18, open: true), Off(RoomUse.Racks, 0, 0, 18, 6),
                    Off(RoomUse.Office, 18, 0, 8, 6), Off(RoomUse.Restroom, 26, 0, 8, 6, via: 1),
                ]),
            SiteKind.GasStation => Plan(
                18,
                13,
                8,
                [Hub(RoomUse.Shop, 0, 4, 18, 9), Off(RoomUse.Store, 0, 0, 8, 4), Off(RoomUse.Office, 8, 0, 5, 4), Off(RoomUse.Restroom, 13, 0, 5, 4)]),
            SiteKind.Bar => Plan(
                20,
                14,
                9,
                [Hub(RoomUse.Barroom, 0, 4, 20, 10), Off(RoomUse.Store, 0, 0, 7, 4), Off(RoomUse.Office, 7, 0, 7, 4), Off(RoomUse.Restroom, 14, 0, 6, 4)]),
            SiteKind.Laundromat => Plan(
                18,
                12,
                8,
                [Hub(RoomUse.Laundry, 0, 4, 18, 8), Off(RoomUse.Store, 0, 0, 8, 4), Off(RoomUse.Office, 8, 0, 5, 4), Off(RoomUse.Restroom, 13, 0, 5, 4)]),
            SiteKind.PawnShop => Plan(
                16,
                14,
                7,
                [Hub(RoomUse.Shop, 0, 5, 16, 9), Off(RoomUse.Lobby, 11, 0, 5, 5, open: true), Off(RoomUse.Store, 0, 0, 11, 5)],
                [Hub(RoomUse.Lobby, 11, 0, 5, 5), Off(RoomUse.Office, 0, 0, 11, 5), Off(RoomUse.Store, 0, 5, 16, 9)]) with
            { Stairs = new(12, 0) },
            SiteKind.Hardware => Plan(
                24,
                16,
                11,
                [Hub(RoomUse.Shop, 0, 5, 24, 11), Off(RoomUse.Workshop, 0, 0, 9, 5), Off(RoomUse.Store, 9, 0, 10, 5), Off(RoomUse.Office, 19, 0, 5, 5)]),
            SiteKind.Convenience => Plan(
                18,
                12,
                8,
                [Hub(RoomUse.Shop, 0, 4, 18, 8), Off(RoomUse.Store, 0, 0, 10, 4), Off(RoomUse.Restroom, 10, 0, 4, 4), Off(RoomUse.Office, 14, 0, 4, 4)]),
            SiteKind.Bank => Plan(
                26,
                20,
                12,
                [
                    Hub(RoomUse.Counters, 0, 9, 26, 11), Off(RoomUse.Office, 0, 0, 6, 9), Off(RoomUse.Office, 6, 0, 6, 9),
                    Off(RoomUse.Council, 12, 0, 6, 9), Off(RoomUse.Vault, 18, 0, 8, 9),
                ]),
            SiteKind.PrintShop => Plan(
                20,
                14,
                9,
                [Hub(RoomUse.Counters, 0, 6, 20, 8), Off(RoomUse.Press, 0, 0, 10, 6), Off(RoomUse.Store, 10, 0, 6, 6), Off(RoomUse.Restroom, 16, 0, 4, 6)]),
            SiteKind.AutoShop => Plan(
                28,
                18,
                3,
                [Hub(RoomUse.Waiting, 0, 12, 8, 6), Off(RoomUse.Office, 0, 6, 8, 6), Off(RoomUse.Store, 0, 0, 8, 6, via: 1), Off(RoomUse.Garage, 8, 0, 20, 18, open: true)]),
            SiteKind.Nightclub => Plan(
                26,
                20,
                10,
                [
                    Hub(RoomUse.Dance, 0, 6, 20, 14), Off(RoomUse.Servery, 0, 0, 12, 6, open: true), Off(RoomUse.Office, 12, 0, 8, 6),
                    Off(RoomUse.Lounge, 20, 0, 6, 13, open: true), Off(RoomUse.Restroom, 20, 13, 6, 7),
                ]),
            SiteKind.TownHall => TownHall(),
            SiteKind.PoliceStation => Plan(
                30,
                22,
                8,
                [
                    Hub(RoomUse.Counters, 0, 14, 18, 8), Off(RoomUse.Office, 0, 0, 10, 14), Off(RoomUse.Council, 10, 0, 8, 6, via: 1),
                    Off(RoomUse.Restroom, 10, 6, 4, 8), Off(RoomUse.Store, 14, 6, 4, 8), new() { Area = new(18, 0, 12, 12), Use = RoomUse.Cells, Via = -1 },
                    Off(RoomUse.Waiting, 18, 12, 12, 10),
                ],
                [Hub(RoomUse.Lobby, 0, 14, 30, 8), Off(RoomUse.Chief, 0, 0, 10, 14), Off(RoomUse.Lockers, 10, 0, 10, 14), Off(RoomUse.Mess, 20, 0, 10, 14)]) with
            { Stairs = new(2, 16) },
            SiteKind.FireStation => Plan(
                22,
                16,
                3,
                [Hub(RoomUse.Lobby, 0, 6, 6, 10), Off(RoomUse.Store, 0, 0, 6, 6), Off(RoomUse.Bay, 6, 0, 16, 16)],
                [
                    Hub(RoomUse.Lobby, 0, 6, 6, 10), Off(RoomUse.Lockers, 0, 0, 6, 6), Off(RoomUse.Bunks, 6, 0, 11, 9), Off(RoomUse.Washroom, 17, 0, 5, 9, via: 2),
                    Off(RoomUse.Mess, 6, 9, 9, 7), Off(RoomUse.Lounge, 15, 9, 7, 7, via: 4),
                ]) with
            { Stairs = new(1, 9) },
            SiteKind.Church => Plan(
                20,
                30,
                6,
                [
                    Hub(RoomUse.Lobby, 0, 24, 20, 6), Off(RoomUse.Sanctuary, 0, 0, 14, 24, open: true), Off(RoomUse.Office, 14, 0, 6, 8, via: 1),
                    Off(RoomUse.Study, 14, 8, 6, 8, via: 1), Off(RoomUse.Mess, 14, 16, 6, 8),
                ]),
            SiteKind.School => School(),
            SiteKind.Library => Plan(
                28,
                20,
                9,
                [
                    Hub(RoomUse.Reading, 0, 8, 20, 12), Off(RoomUse.Stacks, 0, 0, 20, 8, open: true), Off(RoomUse.Study, 20, 0, 8, 7, via: 1),
                    Off(RoomUse.Office, 20, 7, 8, 7), Off(RoomUse.Restroom, 20, 14, 8, 6),
                ]),
            SiteKind.Clinic => Plan(
                28,
                20,
                12,
                [
                    Hub(RoomUse.Waiting, 0, 12, 28, 8), Off(RoomUse.Exam, 0, 0, 7, 12), Off(RoomUse.Exam, 7, 0, 7, 12),
                    Off(RoomUse.Shop, 14, 0, 8, 12), Off(RoomUse.Restroom, 22, 0, 6, 12),
                ],
                [Hub(RoomUse.Lobby, 0, 12, 28, 8), Off(RoomUse.Ward, 0, 0, 10, 12), Off(RoomUse.Ward, 10, 0, 10, 12), Off(RoomUse.Office, 20, 0, 8, 12)]) with
            { Stairs = new(24, 14) },
            SiteKind.PostOffice => Plan(
                22,
                16,
                10,
                [Hub(RoomUse.Counters, 0, 7, 22, 9), Off(RoomUse.Sorting, 0, 0, 12, 7), Off(RoomUse.Office, 12, 0, 5, 7), Off(RoomUse.Loading, 17, 0, 5, 7)]),
            SiteKind.RadioStation => Plan(
                22,
                16,
                10,
                [Hub(RoomUse.Waiting, 0, 9, 22, 7), Off(RoomUse.Studio, 0, 0, 8, 9), Off(RoomUse.Studio, 8, 0, 7, 9), Off(RoomUse.Office, 15, 0, 7, 9)]),
            SiteKind.Newspaper => Plan(
                24,
                18,
                10,
                [Hub(RoomUse.Waiting, 0, 10, 24, 8), Off(RoomUse.Press, 0, 0, 14, 10), Off(RoomUse.Store, 14, 0, 10, 10)],
                [Hub(RoomUse.Office, 0, 10, 24, 8), Off(RoomUse.Chief, 0, 0, 8, 10), Off(RoomUse.Office, 8, 0, 10, 10), Off(RoomUse.Stacks, 18, 0, 6, 10)]) with
            { Stairs = new(20, 12) },
            SiteKind.Warehouse => Plan(
                36,
                26,
                4,
                [
                    Hub(RoomUse.Office, 0, 16, 10, 10), Off(RoomUse.Mess, 0, 5, 10, 11), Off(RoomUse.Restroom, 0, 0, 10, 5, via: 1),
                    Off(RoomUse.Racks, 10, 0, 18, 26), Off(RoomUse.Loading, 28, 0, 8, 26, via: 3, open: true),
                ]),
            SiteKind.Factory => Plan(
                36,
                26,
                4,
                [
                    Hub(RoomUse.Lockers, 0, 18, 10, 8), Off(RoomUse.Mess, 0, 9, 10, 9), Off(RoomUse.Office, 0, 0, 10, 9, via: 1),
                    Off(RoomUse.Machines, 10, 0, 18, 26), Off(RoomUse.Loading, 28, 0, 8, 26, via: 3, open: true),
                ]),
            _ => Sanctum(sanctum),
        };

    // Flats along the back and the front of a hallway, the stairs and the way in between the front two.
    private BuildingLayout Apartments()
    {
        List<RoomDraft> rooms = [Hub(RoomUse.Corridor, 0, 10, 32, 3), Off(RoomUse.Lobby, 11, 13, 10, 10, open: true)];
        Flat(rooms, 1, 0, 11, 5, 0, 7);
        Flat(rooms, 2, 11, 10, 5, 0, 6);
        Flat(rooms, 3, 21, 11, 5, 0, 7);
        Flat(rooms, 4, 0, 11, 13, 18, 7);
        Flat(rooms, 5, 21, 11, 13, 18, 7);
        // Only the ground floor is the lobby: the same space upstairs is shared by the tenants.
        IReadOnlyList<RoomDraft>[] floors = [.. new[] { RoomUse.Lobby, RoomUse.Laundry, RoomUse.Lounge, RoomUse.Lounge }.Select(shared => (IReadOnlyList<RoomDraft>)[rooms[0], rooms[1] with { Use = shared }, .. rooms.Skip(2)])];
        return Plan(32, 23, 15, floors) with { Stairs = new(17, 15), Reserved = new(1, 2) };
    }

    // A living room off the hallway with its kitchen open beside it, and the bedroom and bathroom beyond.
    private void Flat(List<RoomDraft> rooms, int suite, int x, int width, int near, int far, int bedroom)
    {
        int living = rooms.Count;
        rooms.Add(Off(RoomUse.Living, x, near, 6, 5, suite: suite));
        rooms.Add(Off(RoomUse.Kitchen, x + 6, near, width - 6, 5, via: living, open: true, suite: suite));
        // The back flats are couples' flats; those at the front are shared.
        rooms.Add(Off(RoomUse.Bedroom, x, far, bedroom, 5, via: living, beds: suite <= 3 ? 0 : 2, suite: suite, doubles: suite <= 3 ? 1 : 0));
        rooms.Add(Off(RoomUse.Washroom, x + bedroom, far, width - bedroom, 5, via: living + 2, suite: suite));
    }

    // The office and the rooms along the back, each with its bathroom, the walk in front and the stairs at the far end.
    private BuildingLayout Motel()
    {
        List<RoomDraft> ground = [Hub(RoomUse.Corridor, 0, 11, 36, 3), Off(RoomUse.Office, 0, 0, 6, 11)];
        List<RoomDraft> upper = [Hub(RoomUse.Corridor, 0, 11, 36, 3)];
        foreach (int place in Enumerable.Range(0, 5))
        {
            if (place > 0)
            {
                Unit(ground, place, place * 6);
            }

            Unit(upper, place + 1, place * 6);
        }

        ground.Add(Off(RoomUse.Lobby, 30, 0, 6, 11, open: true));
        upper.Add(Off(RoomUse.Lobby, 30, 0, 6, 11, open: true));
        return Plan(36, 14, 3, ground, upper) with { Stairs = new(32, 1), Reserved = new(0, 2) };
    }

    private void Unit(List<RoomDraft> rooms, int suite, int x)
    {
        int unit = rooms.Count;
        rooms.Add(Off(RoomUse.Unit, x, 3, 6, 8, beds: 1, suite: suite));
        rooms.Add(Off(RoomUse.Washroom, x, 0, 6, 3, via: unit, suite: suite));
    }

    private BuildingLayout Mansion()
        => Plan(
            30,
            22,
            14,
            [
                Hub(RoomUse.Lobby, 11, 0, 8, 22), Off(RoomUse.Lounge, 0, 0, 11, 8), Off(RoomUse.Stacks, 0, 8, 11, 7), Off(RoomUse.Study, 0, 15, 11, 7),
                Off(RoomUse.DiningRoom, 19, 0, 11, 9), Off(RoomUse.Kitchen, 19, 9, 11, 7), Off(RoomUse.Washroom, 19, 16, 4, 6), Off(RoomUse.Utility, 23, 16, 7, 6, via: 5),
            ],
            [
                Hub(RoomUse.Lobby, 11, 0, 8, 22), Off(RoomUse.Bedroom, 0, 0, 11, 8, doubles: 1), Off(RoomUse.Washroom, 0, 8, 5, 6, via: 1), Off(RoomUse.Study, 5, 8, 6, 6),
                Off(RoomUse.Bedroom, 0, 14, 11, 8, doubles: 1), Off(RoomUse.Bedroom, 19, 0, 11, 8, doubles: 1), Off(RoomUse.Washroom, 24, 8, 6, 6, via: 5),
                Off(RoomUse.Lounge, 19, 8, 5, 6), Off(RoomUse.Bedroom, 19, 14, 11, 8, doubles: 1),
            ]) with
        { Stairs = new(14, 3) };

    private BuildingLayout TownHall()
        => Plan(
            32,
            24,
            15,
            [
                Hub(RoomUse.Lobby, 10, 10, 12, 14), Off(RoomUse.Corridor, 0, 8, 32, 2, open: true), Off(RoomUse.Office, 0, 0, 8, 8, via: 1),
                Off(RoomUse.Office, 8, 0, 8, 8, via: 1), Off(RoomUse.Stacks, 16, 0, 8, 8, via: 1), Off(RoomUse.Office, 24, 0, 8, 8, via: 1),
                Off(RoomUse.Waiting, 0, 10, 10, 14), Off(RoomUse.Office, 22, 10, 10, 8), Off(RoomUse.Restroom, 22, 18, 10, 6),
            ],
            [
                Hub(RoomUse.Lobby, 10, 10, 12, 14), Off(RoomUse.Corridor, 0, 8, 32, 2, open: true), Off(RoomUse.Chief, 0, 0, 10, 8, via: 1),
                Off(RoomUse.Office, 10, 0, 7, 8, via: 1), Off(RoomUse.Study, 17, 0, 15, 8, via: 1), Off(RoomUse.Council, 0, 10, 10, 14),
                Off(RoomUse.Office, 22, 10, 10, 7), Off(RoomUse.Lounge, 22, 17, 10, 7),
            ]) with
        { Stairs = new(15, 14) };

    private BuildingLayout School()
        => Plan(
            40,
            24,
            19,
            [
                Hub(RoomUse.Corridor, 0, 10, 40, 4), Off(RoomUse.Lobby, 16, 14, 8, 10, open: true), Off(RoomUse.Classroom, 0, 0, 10, 10), Off(RoomUse.Classroom, 10, 0, 10, 10),
                Off(RoomUse.Classroom, 20, 0, 10, 10), Off(RoomUse.Workshop, 30, 0, 10, 10), Off(RoomUse.Office, 0, 14, 8, 10), Off(RoomUse.Restroom, 8, 14, 8, 10),
                Off(RoomUse.Stacks, 24, 14, 16, 10),
            ],
            [
                Hub(RoomUse.Corridor, 0, 10, 40, 4), Off(RoomUse.Lobby, 16, 14, 8, 10, open: true), Off(RoomUse.Classroom, 0, 0, 10, 10), Off(RoomUse.Reading, 10, 0, 10, 10),
                Off(RoomUse.Classroom, 20, 0, 10, 10), Off(RoomUse.Classroom, 30, 0, 10, 10), Off(RoomUse.Classroom, 0, 14, 16, 10), Off(RoomUse.Mess, 24, 14, 10, 10),
                Off(RoomUse.Study, 34, 14, 6, 10),
            ]) with
        { Stairs = new(19, 16) };

    // The main hall is always the first room of the ground floor.
    private BuildingLayout Sanctum(int sanctum)
        => sanctum switch
        {
            <= 3 => Plan(
                18,
                14,
                5,
                [Hub(RoomUse.Sanctum, 0, 0, 11, 14), Off(RoomUse.Dorm, 11, 0, 7, 6), Off(RoomUse.Kitchen, 11, 6, 7, 4), Off(RoomUse.Store, 11, 10, 4, 4), Off(RoomUse.Washroom, 15, 10, 3, 4, via: 3)]),
            4 => Plan(
                22,
                18,
                6,
                [Hub(RoomUse.Sanctum, 0, 0, 13, 18), Off(RoomUse.Kitchen, 13, 0, 9, 6), Off(RoomUse.Stacks, 13, 6, 9, 7), Off(RoomUse.Washroom, 13, 13, 9, 5)],
                [Hub(RoomUse.Lobby, 8, 0, 6, 18), Off(RoomUse.Dorm, 0, 0, 8, 9), Off(RoomUse.Dorm, 0, 9, 8, 9), Off(RoomUse.Dorm, 14, 0, 8, 12), Off(RoomUse.Washroom, 14, 12, 8, 6)]) with
            { Stairs = new(9, 0) },
            5 => Plan(
                28,
                22,
                13,
                [Hub(RoomUse.Sanctum, 7, 0, 14, 22), Off(RoomUse.Dorm, 0, 0, 7, 11), Off(RoomUse.DiningRoom, 0, 11, 7, 11), Off(RoomUse.Workshop, 21, 0, 7, 10), Off(RoomUse.Kitchen, 21, 10, 7, 12)],
                [
                    Hub(RoomUse.Lobby, 11, 0, 6, 22), Off(RoomUse.Dorm, 0, 0, 11, 11), Off(RoomUse.Dorm, 0, 11, 11, 11), Off(RoomUse.Stacks, 17, 0, 11, 8),
                    Off(RoomUse.Ritual, 17, 8, 11, 10), Off(RoomUse.Washroom, 17, 18, 11, 4),
                ]) with
            { Stairs = new(12, 0) },
            _ => Plan(
                34,
                26,
                16,
                [Hub(RoomUse.Sanctum, 9, 0, 16, 26), Off(RoomUse.DiningRoom, 0, 0, 9, 13), Off(RoomUse.Stacks, 0, 13, 9, 13), Off(RoomUse.Workshop, 25, 0, 9, 13), Off(RoomUse.Kitchen, 25, 13, 9, 13)],
                [Hub(RoomUse.Lobby, 13, 0, 8, 26), Off(RoomUse.Dorm, 0, 0, 13, 13), Off(RoomUse.Dorm, 0, 13, 13, 13), Off(RoomUse.Dorm, 21, 0, 13, 13), Off(RoomUse.Dorm, 21, 13, 13, 13)],
                [Hub(RoomUse.Ritual, 9, 0, 16, 26), Off(RoomUse.Stacks, 0, 0, 9, 26), Off(RoomUse.Store, 25, 0, 9, 13), Off(RoomUse.Lounge, 25, 13, 9, 13)]) with
            { Stairs = new(15, 0) },
        };

    private BuildingLayout Plan(int width, int depth, int door, params IReadOnlyList<RoomDraft>[] floors)
        => new() { Width = width, Depth = depth, Door = door, Floors = floors };

    private RoomDraft Hub(RoomUse use, int x, int y, int width, int depth)
        => new() { Area = new(x, y, width, depth), Use = use, Via = -1 };

    private RoomDraft Off(RoomUse use, int x, int y, int width, int depth, int via = 0, bool open = false, int beds = 0, int suite = 0, int doubles = 0)
        => new() { Area = new(x, y, width, depth), Use = use, Via = via, Open = open, Beds = beds, Doubles = doubles, Suite = suite };
}
