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
    /// <param name="home">Which of its kind in the town the building is, so that no two homes are alike.</param>
    /// <param name="town">The town's seed, which settles where that counting begins.</param>
    /// <returns>The layout.</returns>
    BuildingLayout Of(SiteType type, int sanctum, int home = 0, int town = 0);
}

/// <inheritdoc />
internal sealed class BuildingLayouts : IBuildingLayouts
{
    /// <inheritdoc />
    public BuildingLayout Of(SiteType type, int sanctum, int home = 0, int town = 0)
    {
        BuildingLayout layout = Laid(type, sanctum, home, town);
        return type.Metropolitan && type.Storeys > layout.Floors.Count ? Raised(layout, type.Storeys) : layout;
    }

    private BuildingLayout Laid(SiteType type, int sanctum, int home, int town)
    {
        // A home's number picks how it is laid out and done up, and no two of a kind share one.
        int shift = (int)((uint)town % 997);
        int number = shift + home;
        return type.Kind switch
        {
            SiteKind.House1 => Decorated(Family(number), number),
            SiteKind.House2 => Decorated(Townhouse(number), number),
            SiteKind.House3 => Decorated(Bungalow(number), number),
            SiteKind.House4 => Decorated(Ranch(number), number),
            SiteKind.Trailer => Decorated(Trailer(number), number),
            SiteKind.Mansion => Decorated(Mansion(number), number),
            SiteKind.Apartments => type.Metropolitan ? Apartments(shift + (home * 5 * type.Storeys), type.Storeys) : Apartments(shift + (home * 20), 4),
            SiteKind.Motel => type.Metropolitan ? Motel(shift + (home * (4 + (5 * (type.Storeys - 1)))), type.Storeys) : Motel(shift + (home * 9), 2),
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
            SiteKind.Church when type.Metropolitan => Plan(
                28,
                36,
                10,
                [
                    Hub(RoomUse.Lobby, 0, 30, 28, 6), Off(RoomUse.Sanctuary, 0, 0, 20, 30, open: true), Off(RoomUse.Office, 20, 0, 8, 10, via: 1),
                    Off(RoomUse.Study, 20, 10, 8, 10, via: 1), Off(RoomUse.Mess, 20, 20, 8, 10),
                ]),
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
    }

    // Flats along the back and the front of a hallway, the stairs and the way in between the front two.
    private BuildingLayout Family(int number)
    {
        int rest = number;
        bool mirrored = Choose(ref rest, 2) == 1;
        int order = Choose(ref rest, 6);
        int living = new[] { 10, 9, 11 }[Choose(ref rest, 3)];
        int washroom = 3 + Choose(ref rest, 2);
        int wing = 9 + washroom;
        RoomDraft[] back = [Off(RoomUse.Bedroom, 0, 0, 5, 5, via: 1, doubles: 1), Off(RoomUse.Bedroom, 0, 0, 4, 5, via: 1, beds: 2), Off(RoomUse.Washroom, 0, 0, washroom, 5, via: 1)];
        BuildingLayout layout = Plan(
            18,
            13,
            4,
            [
                Hub(RoomUse.Living, 0, 7, living, 6), Off(RoomUse.Corridor, 0, 5, wing, 2, open: true), .. Strip(Arranged(back, order)),
                Off(RoomUse.DiningRoom, living, 7, 18 - living, 6), Off(RoomUse.Kitchen, wing, 0, 18 - wing, 7, via: 5),
            ]);
        return mirrored ? Mirrored(layout) : layout;
    }

    private BuildingLayout Townhouse(int number)
    {
        int rest = number;
        bool mirrored = Choose(ref rest, 2) == 1;
        int downstairs = Choose(ref rest, 2);
        int study = 5 - Choose(ref rest, 2);
        int back = 6 - Choose(ref rest, 2);
        int upstairs = Choose(ref rest, 2);
        bool twinsBehind = Choose(ref rest, 2) == 1;
        RoomDraft[] workrooms = [Off(RoomUse.Study, 0, 0, study, back), Off(RoomUse.Utility, 0, 0, 8 - study, back)];
        RoomDraft[] upper = [Off(RoomUse.Bedroom, 0, 0, 5, back, doubles: 1), Off(RoomUse.Washroom, 0, 0, 4, back)];
        BuildingLayout layout = Plan(
            14,
            12,
            3,
            [
                Hub(RoomUse.Living, 0, back, 8, 12 - back), Off(RoomUse.DiningRoom, 8, back, 6, 12 - back, open: true), Off(RoomUse.Kitchen, 8, 0, 6, back, via: 1),
                .. Strip(Arranged(workrooms, downstairs)),
            ],
            [
                Hub(RoomUse.Lobby, 0, back, 9, 12 - back), .. Strip(Arranged(upper, upstairs)),
                Off(RoomUse.Bedroom, 9, 0, 5, back, via: 4, beds: twinsBehind ? 2 : 0, doubles: twinsBehind ? 0 : 1),
                Off(RoomUse.Bedroom, 9, back, 5, 12 - back, beds: twinsBehind ? 0 : 2, doubles: twinsBehind ? 1 : 0),
            ]) with
        { Stairs = new(6, 7) };
        return mirrored ? Mirrored(layout) : layout;
    }

    private BuildingLayout Bungalow(int number)
    {
        int rest = number;
        bool mirrored = Choose(ref rest, 2) == 1;
        int order = Choose(ref rest, 6);
        int living = new[] { 8, 7, 9 }[Choose(ref rest, 3)];
        int back = 6 - Choose(ref rest, 2);
        // No two rooms of a width, so that every order of them is a plan of its own.
        RoomDraft[] behind = [Off(RoomUse.Bedroom, 0, 0, 6, back, doubles: 1), Off(RoomUse.Bedroom, 0, 0, 5, back, beds: 2), Off(RoomUse.Washroom, 0, 0, 3, back)];
        BuildingLayout layout = Plan(
            14,
            11,
            3,
            [
                Hub(RoomUse.Living, 0, back, living, 11 - back), Off(RoomUse.Kitchen, living, back, 14 - living, 11 - back),
                // Each opens off whichever front room more of it lies against.
                .. Strip(Arranged(behind, order)).Select(room => room with { Via = room.Area.Position.X + (room.Area.Size.X / 2) < living ? 0 : 1 }),
            ]);
        return mirrored ? Mirrored(layout) : layout;
    }

    private BuildingLayout Ranch(int number)
    {
        int rest = number;
        bool mirrored = Choose(ref rest, 2) == 1;
        int order = Choose(ref rest, 24);
        int workshop = new[] { 5, 4, 6 }[Choose(ref rest, 3)];
        RoomDraft[] back =
        [
            Off(RoomUse.Bedroom, 0, 0, 7, 4, via: 1, doubles: 1), Off(RoomUse.Bedroom, 0, 0, 6, 4, via: 1, beds: 2),
            Off(RoomUse.Washroom, 0, 0, 3, 4, via: 1), Off(RoomUse.Bedroom, 0, 0, 4, 4, via: 1, beds: 2),
        ];
        BuildingLayout layout = Plan(
            20,
            12,
            9,
            [
                Hub(RoomUse.Living, workshop, 6, 14 - workshop, 6), Off(RoomUse.Corridor, 0, 4, 20, 2, open: true), Off(RoomUse.Kitchen, 14, 6, 6, 6),
                Off(RoomUse.Workshop, 0, 6, workshop, 6), .. Strip(Arranged(back, order)),
            ]);
        return mirrored ? Mirrored(layout) : layout;
    }

    // Four rooms in a row, each opening off its neighbor on the way to the living room.
    private BuildingLayout Trailer(int number)
    {
        int rest = number;
        bool mirrored = Choose(ref rest, 2) == 1;
        int[] row = new int[][] { [1, 0, 2, 3], [1, 2, 0, 3], [3, 1, 0, 2] }[Choose(ref rest, 3)];
        (int bedroom, int living, int kitchen) = new[] { (4, 5, 3), (5, 4, 3), (4, 4, 4) }[Choose(ref rest, 3)];
        int depth = 5 + Choose(ref rest, 2);
        RoomDraft[] rooms =
        [
            Hub(RoomUse.Living, 0, 0, living, depth), Off(RoomUse.Bedroom, 0, 0, bedroom, depth, doubles: 1),
            Off(RoomUse.Kitchen, 0, 0, kitchen, depth), Off(RoomUse.Washroom, 0, 0, 2, depth),
        ];
        int middle = Array.IndexOf(row, 0);
        int x = 0;
        foreach ((int index, int place) in row.Select((index, place) => (index, place)))
        {
            RoomDraft room = rooms[index];
            rooms[index] = room with
            {
                Area = new(x, 0, room.Area.Size.X, depth),
                Via = place == middle ? -1 : row[place + Math.Sign(middle - place)],
                Open = room.Use == RoomUse.Kitchen && Math.Abs(place - middle) == 1,
            };
            x += room.Area.Size.X;
        }

        BuildingLayout layout = Plan(x, depth, rooms[0].Area.Position.X + 2, rooms);
        return mirrored ? Mirrored(layout) : layout;
    }

    private BuildingLayout Mansion(int number)
    {
        int rest = number;
        bool mirrored = Choose(ref rest, 2) == 1;
        int order = Choose(ref rest, 6);
        RoomDraft[] wing = [Off(RoomUse.Lounge, 0, 0, 11, 8), Off(RoomUse.Stacks, 0, 0, 11, 7), Off(RoomUse.Study, 0, 0, 11, 7)];
        int y = 0;
        foreach (int index in Arranged([0, 1, 2], order))
        {
            wing[index] = wing[index] with { Area = new(0, y, 11, wing[index].Area.Size.Y) };
            y += wing[index].Area.Size.Y;
        }

        BuildingLayout layout = Plan(
            30,
            22,
            14,
            [
                Hub(RoomUse.Lobby, 11, 0, 8, 22), .. wing,
                Off(RoomUse.DiningRoom, 19, 0, 11, 9), Off(RoomUse.Kitchen, 19, 9, 11, 7), Off(RoomUse.Washroom, 19, 16, 4, 6), Off(RoomUse.Utility, 23, 16, 7, 6, via: 5),
            ],
            [
                Hub(RoomUse.Lobby, 11, 0, 8, 22), Off(RoomUse.Bedroom, 0, 0, 11, 8, doubles: 1), Off(RoomUse.Washroom, 0, 8, 5, 6, via: 1), Off(RoomUse.Study, 5, 8, 6, 6),
                Off(RoomUse.Bedroom, 0, 14, 11, 8, doubles: 1), Off(RoomUse.Bedroom, 19, 0, 11, 8, doubles: 1), Off(RoomUse.Washroom, 24, 8, 6, 6, via: 5),
                Off(RoomUse.Lounge, 19, 8, 5, 6), Off(RoomUse.Bedroom, 19, 14, 11, 8, doubles: 1),
            ]) with
        { Stairs = new(14, 3) };
        return mirrored ? Mirrored(layout) : layout;
    }

    private BuildingLayout Apartments(int first, int storeys)
    {
        // Only the ground floor is the lobby: the same space upstairs is shared by the tenants.
        RoomUse[] shared = [RoomUse.Lobby, RoomUse.Laundry, .. Enumerable.Repeat(RoomUse.Lounge, storeys - 2)];
        (int X, int Width, bool Behind)[] flats = [(0, 11, false), (11, 10, false), (21, 11, false), (0, 11, true), (21, 11, true)];
        List<IReadOnlyList<RoomDraft>> floors = [];
        foreach ((RoomUse use, int level) in shared.Select((use, level) => (use, level)))
        {
            List<RoomDraft> rooms = [Hub(RoomUse.Corridor, 0, 10, 32, 3), Off(use, 11, 13, 10, 10, open: true)];
            foreach (((int x, int width, bool behind), int place) in flats.Select((flat, place) => (flat, place)))
            {
                Flat(rooms, place + 1, x, width, behind, first + (level * flats.Length) + place);
            }

            floors.Add(rooms);
        }

        return Plan(32, 23, 15, [.. floors]) with { Stairs = new(17, 15), Reserved = new(1, 2) };
    }

    // A living room off the hallway, with a kitchen, a bedroom and a bathroom arranged about it one of several ways.
    // The living room is always listed first.
    private void Flat(List<RoomDraft> rooms, int suite, int x, int width, bool behind, int number)
    {
        int rest = number;
        int style = Choose(ref rest, 4);
        bool mirrored = Choose(ref rest, 2) == 1;
        int near = new[] { 5, 6, 4 }[Choose(ref rest, 3)];
        int slim = Choose(ref rest, 2);
        int far = 10 - near;
        int living = rooms.Count;

        // Measured across the flat and in from the hallway, which the flats in front have beneath them.
        RoomDraft Part(RoomUse use, int across, int inward, int wide, int deep, int via, bool open = false)
            => Off(use, x + (mirrored ? width - across - wide : across), behind ? 13 + inward : 10 - inward - deep, wide, deep, via: via, open: open, suite: suite) with
            { Decor = number + 1 };

        // The back flats are couples' flats; those at the front are shared.
        RoomDraft Sleeping(RoomDraft room)
            => room with { Beds = suite <= 3 ? 0 : 2, Doubles = suite <= 3 ? 1 : 0 };

        switch (style)
        {
            case 0 or 1:
                int sitting = 6 + slim;
                rooms.Add(Part(RoomUse.Living, 0, 0, sitting, near, 0));
                rooms.Add(Part(RoomUse.Kitchen, sitting, 0, width - sitting, near, living, open: true));
                rooms.Add(Sleeping(Part(RoomUse.Bedroom, style == 0 ? 0 : 4, near, width - 4, far, living)));
                rooms.Add(Part(RoomUse.Washroom, style == 0 ? width - 4 : 0, near, 4, far, style == 0 ? living + 2 : living));
                break;
            case 2:
                int washroom = 3 - slim;
                rooms.Add(Part(RoomUse.Living, 0, 0, width, near, 0));
                rooms.Add(Part(RoomUse.Kitchen, 0, near, 3, far, living));
                rooms.Add(Sleeping(Part(RoomUse.Bedroom, 3, near, width - 3 - washroom, far, living)));
                rooms.Add(Part(RoomUse.Washroom, width - washroom, near, washroom, far, living));
                break;
            default:
                int bedroom = 5 - slim;
                rooms.Add(Part(RoomUse.Living, bedroom, 0, width - bedroom, near, 0));
                rooms.Add(Part(RoomUse.Kitchen, bedroom, near, 3, far, living));
                rooms.Add(Sleeping(Part(RoomUse.Bedroom, 0, 0, bedroom, 10, living)));
                rooms.Add(Part(RoomUse.Washroom, bedroom + 3, near, width - bedroom - 3, far, living));
                break;
        }
    }

    // The office and the rooms along the back, each with its bathroom, the walk in front and the stairs at the far end.
    private BuildingLayout Motel(int first, int storeys)
    {
        List<RoomDraft> ground = [Hub(RoomUse.Corridor, 0, 11, 36, 3), Off(RoomUse.Office, 0, 0, 6, 11)];
        List<List<RoomDraft>> upper = [.. Enumerable.Range(0, storeys - 1).Select(_ => (List<RoomDraft>)[Hub(RoomUse.Corridor, 0, 11, 36, 3)])];
        foreach (int place in Enumerable.Range(0, 5))
        {
            if (place > 0)
            {
                Unit(ground, place, place * 6, first + place - 1);
            }

            foreach ((List<RoomDraft> floor, int level) in upper.Select((floor, level) => (floor, level)))
            {
                Unit(floor, place + 1, place * 6, first + 4 + (level * 5) + place);
            }
        }

        ground.Add(Off(RoomUse.Lobby, 30, 0, 6, 11, open: true));
        foreach (List<RoomDraft> floor in upper)
        {
            floor.Add(Off(RoomUse.Lobby, 30, 0, 6, 11, open: true));
        }

        return Plan(36, 14, 3, [ground, .. upper]) with { Stairs = new(32, 1), Reserved = new(0, 2) };
    }

    // The room itself is listed first. Behind it is a bathroom, alone or beside a kitchenette or a writing nook.
    private void Unit(List<RoomDraft> rooms, int suite, int x, int number)
    {
        int rest = number;
        int style = Choose(ref rest, 5);
        int back = 3 + Choose(ref rest, 2);
        int unit = rooms.Count;
        int decor = number + 1;
        rooms.Add(Off(RoomUse.Unit, x, back, 6, 11 - back, beds: 1, suite: suite) with { Decor = decor });
        if (style == 0)
        {
            rooms.Add(Off(RoomUse.Washroom, x, 0, 6, back, via: unit, suite: suite) with { Decor = decor });
            return;
        }

        bool washroomFirst = style is 1 or 3;
        rooms.Add(Off(RoomUse.Washroom, washroomFirst ? x : x + 3, 0, 3, back, via: unit, suite: suite) with { Decor = decor });
        rooms.Add(Off(style <= 2 ? RoomUse.Kitchen : RoomUse.Study, washroomFirst ? x + 3 : x, 0, 3, back, via: unit, suite: suite) with { Decor = decor });
    }

    // A building of one floor gets offices above its hall, the stairs at the back of the hall; one of several floors goes on
    // with its upper floor repeated.
    private BuildingLayout Raised(BuildingLayout layout, int storeys)
    {
        List<IReadOnlyList<RoomDraft>> floors = [.. layout.Floors];
        Vector2I? stairs = layout.Stairs;
        if (layout.Floors.Count == 1)
        {
            RoomDraft hall = layout.Floors[0].First(room => room.Via < 0);
            stairs = new Vector2I(hall.Area.End.X - 3, hall.Area.Position.Y);
            RoomUse[] uses = [RoomUse.Office, RoomUse.Office, RoomUse.Study, RoomUse.Office, RoomUse.Council, RoomUse.Stacks];
            int turn = 0;
            floors.Add([.. layout.Floors[0].Select(room => room.Via < 0 ? room with { Use = RoomUse.Lobby } : room with { Use = uses[turn++ % uses.Length], Beds = 0, Doubles = 0, Suite = 0, Decor = 0 })]);
        }

        while (floors.Count < storeys)
        {
            floors.Add(layout.Floors.Count > 1 ? layout.Floors[1 + ((floors.Count - 1) % (layout.Floors.Count - 1))] : floors[1]);
        }

        return layout with { Floors = floors, Stairs = stairs };
    }

    // Takes the next choice out of a home's number.
    private int Choose(ref int number, int options)
    {
        int choice = number % options;
        number /= options;
        return choice;
    }

    // One of every order the items can be put in, the first of them leaving them as they are.
    private List<T> Arranged<T>(IReadOnlyList<T> items, int order)
    {
        List<T> left = [.. items];
        List<T> arranged = [];
        while (left.Count > 0)
        {
            int next = order % left.Count;
            order /= left.Count;
            arranged.Add(left[next]);
            left.RemoveAt(next);
        }

        return arranged;
    }

    private IEnumerable<RoomDraft> Strip(IEnumerable<RoomDraft> rooms)
    {
        int x = 0;
        foreach (RoomDraft room in rooms)
        {
            yield return room with { Area = new(x, room.Area.Position.Y, room.Area.Size.X, room.Area.Size.Y) };
            x += room.Area.Size.X;
        }
    }

    private BuildingLayout Mirrored(BuildingLayout layout)
        => layout with
        {
            Door = layout.Width - 1 - layout.Door,
            // The two flights together are two cells wide.
            Stairs = layout.Stairs is Vector2I foot ? new Vector2I(layout.Width - 2 - foot.X, foot.Y) : null,
            Floors = [.. layout.Floors.Select(floor => (IReadOnlyList<RoomDraft>)[.. floor.Select(room => room with
                {
                    Area = new(layout.Width - room.Area.End.X, room.Area.Position.Y, room.Area.Size.X, room.Area.Size.Y),
                })])],
        };

    private BuildingLayout Decorated(BuildingLayout layout, int number)
        => layout with { Floors = [.. layout.Floors.Select(floor => (IReadOnlyList<RoomDraft>)[.. floor.Select(room => room with { Decor = number + 1 })])] };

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
