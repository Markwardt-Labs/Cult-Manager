namespace Markwardt.CultManager;

/// <summary>
/// Lays out the inside of buildings: always the same way for the same one, and differently for each home.
/// </summary>
internal interface IInteriorPlanner
{
    /// <summary>
    /// Lays out a building.
    /// </summary>
    /// <param name="type">The kind of building.</param>
    /// <param name="sanctum">The rung of the prophet's homes, which sizes and dresses the cult's own.</param>
    /// <param name="seat">Whether it is where the cult makes its home just now.</param>
    /// <param name="lodgers">Those who live in it, the prophet aside, in the order rooms are given out.</param>
    /// <param name="couples">Who shares a bed with whom, each of a couple naming the other.</param>
    /// <param name="home">Which of its kind in the town the building is, so that no two homes are alike.</param>
    /// <param name="town">The town's seed, which settles where that counting begins.</param>
    /// <param name="upgrades">The rooms fitted to the cult's own house, each of which gives it a room of its own.</param>
    /// <returns>The inside.</returns>
    BuildingPlan Plan(SiteType type, int sanctum, bool seat = false, IReadOnlyList<int>? lodgers = null, IReadOnlyDictionary<int, int>? couples = null, int home = 0, int town = 0, IReadOnlyCollection<Upgrade>? upgrades = null);
}

/// <inheritdoc />
internal sealed class InteriorPlanner(IBuildingLayouts layouts, IRoomFurnisher furnisher, IHomeAnnexes annexes) : IInteriorPlanner
{
    /// <inheritdoc />
    public BuildingPlan Plan(SiteType type, int sanctum, bool seat = false, IReadOnlyList<int>? lodgers = null, IReadOnlyDictionary<int, int>? couples = null, int home = 0, int town = 0, IReadOnlyCollection<Upgrade>? upgrades = null)
    {
        BuildingLayout layout = layouts.Of(type, sanctum, home, town);
        if (type.Kind == SiteKind.Headquarters && upgrades is not null)
        {
            layout = annexes.Add(layout, upgrades);
        }

        // The cult's own room is the one kept back for it, or the main hall of its own house.
        RoomAddress? own = !seat ? null : layout.Reserved ?? (type.Kind == SiteKind.Headquarters ? new RoomAddress(0, 0) : null);
        List<FloorPlan> floors = [.. Enumerable.Range(0, layout.Floors.Count).Select(level => Storey(type, sanctum, layout, level, own))];
        Vector2I doorCell = new(layout.Door, layout.Depth - 1);
        BuildingPlan plan = new()
        {
            Width = layout.Width,
            Depth = layout.Depth,
            Door = layout.Door,
            Floors = floors,
            Stairs = layout.Stairs,
            Heart = own ?? new RoomAddress(0, floors[0].RoomAt(doorCell)),
            Seat = own is not null,
        };
        Lodge(plan, layout, lodgers ?? [], couples ?? new Dictionary<int, int>());
        return plan;
    }

    private FloorPlan Storey(SiteType type, int sanctum, BuildingLayout layout, int level, RoomAddress? own)
    {
        IReadOnlyList<RoomDraft> drafts = layout.Floors[level];
        FloorPlan floor = new()
        {
            Width = layout.Width,
            Depth = layout.Depth,
            Rooms = [.. drafts.Select((draft, index) => Finished(type, sanctum, draft, own == new RoomAddress(level, index)))],
        };

        HashSet<Vector2I> stairs = [];
        HashSet<Vector2I> kept = [];
        if (layout.Stairs is Vector2I foot)
        {
            // The flight up and the flight down stand side by side, each entered from the cell before it.
            stairs.UnionWith([foot, foot + Vector2I.Down, foot + Vector2I.Right, foot + Vector2I.One]);
            kept.UnionWith([foot + new Vector2I(0, 2), foot + new Vector2I(1, 2)]);
            if (level < layout.Floors.Count - 1)
            {
                floor.Add(new() { Kind = FurnitureKind.StairsUp, Cell = foot });
            }

            if (level > 0)
            {
                floor.Add(new() { Kind = FurnitureKind.StairsDown, Cell = foot + Vector2I.Right });
            }
        }

        if (level == 0)
        {
            kept.Add(new(layout.Door, layout.Depth - 1));
        }

        for (int index = 0; index < drafts.Count; index++)
        {
            if (drafts[index].Via >= 0)
            {
                Open(floor, drafts[index], drafts[drafts[index].Via], stairs, kept);
            }
        }

        foreach (Room room in floor.Rooms)
        {
            furnisher.Furnish(new() { Site = type.Kind, Floor = floor, Level = level, Room = room, Kept = [.. kept] });
        }

        if (level == 0)
        {
            floor.Add(new() { Kind = FurnitureKind.Mat, Cell = new(layout.Door, layout.Depth - 1) });
        }

        return floor;
    }

    // A doorway in the middle of the shared wall, or as near it as the stairs allow; or no side wall at all.
    private void Open(FloorPlan floor, RoomDraft room, RoomDraft other, HashSet<Vector2I> stairs, HashSet<Vector2I> kept)
    {
        List<(Vector2I, Vector2I)> shared = Shared(room.Area, other.Area);
        if (shared.Count == 0)
        {
            throw new InvalidOperationException($"The {room.Use} does not touch the {other.Use} it opens off.");
        }

        (Vector2I First, Vector2I Second) way = shared
            .Select((pair, index) => (pair, off: Math.Abs(index - (shared.Count / 2))))
            .Where(choice => !stairs.Contains(choice.pair.Item1) && !stairs.Contains(choice.pair.Item2))
            .OrderBy(choice => choice.off)
            .First()
            .pair;
        // Only a side wall is ever left out: a wall along the back or the front is always seen.
        bool walled = !room.Open || shared[0].Item1.X == shared[0].Item2.X;
        floor.Doorways.UnionWith(walled ? [way] : shared);
        if (walled)
        {
            floor.Doors.Add(way);
        }

        kept.UnionWith([way.First, way.Second]);
    }

    private List<(Vector2I, Vector2I)> Shared(Rect2I room, Rect2I other)
    {
        List<(Vector2I, Vector2I)> pairs = [];
        for (int x = room.Position.X; x < room.End.X; x++)
        {
            for (int y = room.Position.Y; y < room.End.Y; y++)
            {
                Vector2I cell = new(x, y);
                foreach (Vector2I next in new[] { cell + Vector2I.Right, cell + Vector2I.Down, cell + Vector2I.Left, cell + Vector2I.Up }.Where(other.HasPoint))
                {
                    pairs.Add(cell < next ? (cell, next) : (next, cell));
                }
            }
        }

        return pairs;
    }

    private Room Finished(SiteType type, int sanctum, RoomDraft draft, bool own)
    {
        RoomUse use = own && draft.Use != RoomUse.Sanctum ? RoomUse.Shrine : draft.Use;
        (FloorStyle floor, WallStyle walls) = Finish(type.Kind, sanctum);
        (floor, walls) = use switch
        {
            RoomUse.Shrine => (FloorStyle.RedCarpet, WallStyle.Dark),
            RoomUse.Kitchen or RoomUse.Utility when type.Kind != SiteKind.Headquarters => (FloorStyle.Checker, WallStyle.Tiled),
            RoomUse.Washroom or RoomUse.Restroom when type.Kind != SiteKind.Headquarters => (FloorStyle.Tiles, WallStyle.Tiled),
            RoomUse.DiningRoom or RoomUse.Study when type.Kind != SiteKind.Headquarters => (FloorStyle.Boards, walls),
            RoomUse.Loading => (FloorStyle.Concrete, WallStyle.Concrete),
            RoomUse.Bedroom => (FloorStyle.BlueCarpet, walls),
            RoomUse.Store or RoomUse.Racks or RoomUse.Press when type.Kind != SiteKind.Headquarters => (FloorStyle.Concrete, WallStyle.Brick),
            RoomUse.Garage or RoomUse.Bay or RoomUse.Vault => (FloorStyle.Concrete, WallStyle.Concrete),
            RoomUse.Cells => (FloorStyle.Concrete, WallStyle.Concrete),
            RoomUse.Corridor => (type.Kind == SiteKind.Motel ? FloorStyle.Concrete : FloorStyle.Tiles, walls),
            _ => (floor, walls),
        };
        if (draft.Decor > 0 && use != RoomUse.Shrine)
        {
            (floor, walls) = Redone(type.Kind, draft, (floor, walls));
        }

        return new()
        {
            Area = draft.Area,
            Use = use,
            Floor = floor,
            Walls = walls,
            Private = draft.Suite > 0 || use is RoomUse.Unit or RoomUse.Bedroom or RoomUse.Shrine,
            Beds = draft.Beds,
            Doubles = draft.Doubles,
            Suite = draft.Suite,
            Decor = draft.Decor,
        };
    }

    // Homes of a kind take their floors and walls by turns, starting from what is usual for it.
    private (FloorStyle Floor, WallStyle Walls) Redone(SiteKind kind, RoomDraft draft, (FloorStyle Floor, WallStyle Walls) usual)
    {
        (IReadOnlyList<FloorStyle> floors, IReadOnlyList<WallStyle> walls) = draft.Use switch
        {
            RoomUse.Kitchen or RoomUse.Utility => (
                [FloorStyle.Checker, FloorStyle.Tiles, FloorStyle.Boards, FloorStyle.Flagstone],
                (IReadOnlyList<WallStyle>)[WallStyle.Tiled, WallStyle.Cream, WallStyle.Blue, WallStyle.Brick]),
            RoomUse.Washroom => ([FloorStyle.Tiles, FloorStyle.Checker, FloorStyle.Marble], [WallStyle.Tiled, WallStyle.Blue, WallStyle.Concrete, WallStyle.Cream]),
            _ => (Floors(kind, draft.Use, usual.Floor), Walls(kind, usual.Walls)),
        };
        // Two rooms of one home need not match either.
        int turn = draft.Decor - 1 + (draft.Use == RoomUse.Bedroom ? 1 + draft.Area.Position.X : 0);
        return (floors[((turn / walls.Count) + turn) % floors.Count], walls[turn % walls.Count]);
    }

    private IReadOnlyList<FloorStyle> Floors(SiteKind kind, RoomUse use, FloorStyle usual)
        => use == RoomUse.Bedroom ? [FloorStyle.BlueCarpet, FloorStyle.RedCarpet, FloorStyle.Boards]
            : kind switch
            {
                SiteKind.Mansion => [FloorStyle.Marble, FloorStyle.Boards, FloorStyle.RedCarpet, FloorStyle.BlueCarpet],
                SiteKind.Motel => [FloorStyle.RedCarpet, FloorStyle.BlueCarpet, FloorStyle.Boards, FloorStyle.Tiles],
                _ => [.. new[] { usual, FloorStyle.Boards, FloorStyle.RedCarpet, FloorStyle.BlueCarpet, FloorStyle.Tiles }.Distinct()],
            };

    private IReadOnlyList<WallStyle> Walls(SiteKind kind, WallStyle usual)
        => kind switch
        {
            SiteKind.Trailer => [WallStyle.Panelled, WallStyle.Cream, WallStyle.Blue, WallStyle.Striped],
            SiteKind.Mansion => [WallStyle.Panelled, WallStyle.Striped, WallStyle.Stone, WallStyle.Cream, WallStyle.Dark],
            _ => [.. new[] { usual, WallStyle.Cream, WallStyle.Striped, WallStyle.Blue, WallStyle.Panelled, WallStyle.Brick }.Distinct()],
        };

    // Beds are dealt out floor by floor, leaving the cult's own for the prophet.
    private void Lodge(BuildingPlan plan, BuildingLayout layout, IReadOnlyList<int> lodgers, IReadOnlyDictionary<int, int> couples)
    {
        List<(RoomAddress Address, Room Room)> rooms =
        [
            .. plan.Floors.SelectMany((floor, level) => floor.Rooms.Select((room, index) => (Address: new RoomAddress(level, index), Room: room)))
                .Where(entry => layout.Reserved is not RoomAddress kept || !Together(plan, entry.Address, kept)),
        ];
        Queue<RoomAddress> doubles = new(rooms.SelectMany(entry => Enumerable.Repeat(entry.Address, entry.Room.Doubles)));
        List<int> alone = [];
        foreach (int person in lodgers.Where(person => !plan.Lodgings.ContainsKey(person)))
        {
            if (couples.TryGetValue(person, out int other) && lodgers.Contains(other) && doubles.TryDequeue(out RoomAddress shared))
            {
                plan.Lodgings[person] = shared;
                plan.Lodgings[other] = shared;
            }
            else
            {
                alone.Add(person);
            }
        }

        // One to a single bed, then one to each double left over, and only then two strangers to a double.
        List<RoomAddress> places = [.. rooms.SelectMany(entry => Enumerable.Repeat(entry.Address, entry.Room.Beds)), .. doubles, .. doubles];
        foreach ((int person, RoomAddress place) in alone.Zip(places))
        {
            plan.Lodgings[person] = place;
        }

        if (plan.Seat)
        {
            // The prophet is always the first of the townspeople.
            plan.Lodgings[0] = plan.Heart;
        }
    }

    private bool Together(BuildingPlan plan, RoomAddress first, RoomAddress second)
        => first == second || (first.Floor == second.Floor && plan.At(first).Suite > 0 && plan.At(first).Suite == plan.At(second).Suite);

    private (FloorStyle Floor, WallStyle Walls) Finish(SiteKind kind, int sanctum)
        => kind switch
        {
            SiteKind.House1 => (FloorStyle.Boards, WallStyle.Cream),
            SiteKind.House2 => (FloorStyle.Boards, WallStyle.Striped),
            SiteKind.House3 => (FloorStyle.Boards, WallStyle.Blue),
            SiteKind.House4 => (FloorStyle.BlueCarpet, WallStyle.Cream),
            SiteKind.Apartments => (FloorStyle.Boards, WallStyle.Cream),
            SiteKind.Trailer => (FloorStyle.Boards, WallStyle.Panelled),
            SiteKind.Mansion => (FloorStyle.Marble, WallStyle.Panelled),
            SiteKind.Cafe => (FloorStyle.Boards, WallStyle.Striped),
            SiteKind.BurgerBar => (FloorStyle.Checker, WallStyle.Tiled),
            SiteKind.Cinema => (FloorStyle.RedCarpet, WallStyle.Dark),
            SiteKind.Gym => (FloorStyle.Concrete, WallStyle.Blue),
            SiteKind.Motel => (FloorStyle.RedCarpet, WallStyle.Striped),
            SiteKind.Diner => (FloorStyle.Checker, WallStyle.Tiled),
            SiteKind.Supermarket or SiteKind.Convenience => (FloorStyle.Tiles, WallStyle.Cream),
            SiteKind.GasStation => (FloorStyle.Checker, WallStyle.Cream),
            SiteKind.Bar => (FloorStyle.Boards, WallStyle.Brick),
            SiteKind.Laundromat => (FloorStyle.Checker, WallStyle.Blue),
            SiteKind.PawnShop or SiteKind.Hardware => (FloorStyle.Boards, WallStyle.Panelled),
            SiteKind.Bank or SiteKind.TownHall => (FloorStyle.Marble, WallStyle.Panelled),
            SiteKind.PrintShop or SiteKind.Warehouse => (FloorStyle.Concrete, WallStyle.Brick),
            SiteKind.AutoShop or SiteKind.Factory or SiteKind.FireStation => (FloorStyle.Concrete, WallStyle.Concrete),
            SiteKind.Nightclub => (FloorStyle.BlackStone, WallStyle.Brick),
            SiteKind.PoliceStation => (FloorStyle.Tiles, WallStyle.Concrete),
            SiteKind.Church => (FloorStyle.Boards, WallStyle.Stone),
            SiteKind.School => (FloorStyle.Checker, WallStyle.Striped),
            SiteKind.Library => (FloorStyle.RedCarpet, WallStyle.Panelled),
            SiteKind.Clinic => (FloorStyle.Tiles, WallStyle.Tiled),
            SiteKind.PostOffice => (FloorStyle.Tiles, WallStyle.Blue),
            SiteKind.RadioStation or SiteKind.Newspaper => (FloorStyle.BlueCarpet, WallStyle.Cream),
            _ => sanctum switch
            {
                <= 3 => (FloorStyle.Boards, WallStyle.Panelled),
                4 => (FloorStyle.RedCarpet, WallStyle.Striped),
                5 => (FloorStyle.Flagstone, WallStyle.Stone),
                _ => (FloorStyle.BlackStone, WallStyle.Dark),
            },
        };
}
