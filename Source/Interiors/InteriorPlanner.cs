namespace Markwardt.CultManager;

/// <summary>
/// Lays out the inside of each kind of building, always the same way for the same kind.
/// </summary>
internal interface IInteriorPlanner
{
    /// <summary>
    /// Lays out a building.
    /// </summary>
    /// <param name="type">The kind of building.</param>
    /// <param name="sanctum">The rung of the prophet's homes, which dresses the cult's own.</param>
    /// <returns>The room.</returns>
    RoomPlan Plan(SiteType type, int sanctum);
}

/// <inheritdoc />
internal sealed class InteriorPlanner : IInteriorPlanner
{
    /// <inheritdoc />
    public RoomPlan Plan(SiteType type, int sanctum)
    {
        // Rooms are smaller than the largest footprints, so that people stay large enough to make out.
        int width = Math.Clamp(type.Width, 7, 12);
        int depth = Math.Clamp(type.Depth, 6, 9);
        (FloorStyle floor, WallStyle walls) = Finish(type.Kind, sanctum);
        RoomPlan room = new()
        {
            Width = width,
            Depth = depth,
            Door = Math.Clamp((int)Math.Round(type.Door * width / (double)type.Width), 1, width - 2),
            Floor = floor,
            Walls = walls,
        };
        Furnish(room, type);
        Put(room, FurnitureKind.Mat, room.Door, depth - 1);
        return room;
    }

    private (FloorStyle Floor, WallStyle Walls) Finish(SiteKind kind, int sanctum)
        => kind switch
        {
            SiteKind.House1 => (FloorStyle.Boards, WallStyle.Cream),
            SiteKind.House2 => (FloorStyle.Boards, WallStyle.Striped),
            SiteKind.House3 => (FloorStyle.Boards, WallStyle.Blue),
            SiteKind.House4 => (FloorStyle.BlueCarpet, WallStyle.Cream),
            SiteKind.Apartments => (FloorStyle.Boards, WallStyle.Cream),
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

    // The row inside the front edge is kept clear but for the wall at column zero, so the door is never blocked.
    private void Furnish(RoomPlan room, SiteType type)
    {
        int width = room.Width;
        switch (type.Kind)
        {
            case SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4:
                Home(room, Math.Clamp(type.Residents, 1, 4));
                break;
            case SiteKind.Apartments:
                foreach (int x in Enumerable.Range(0, 8))
                {
                    Bed(room, x, 0);
                }

                foreach (int x in Enumerable.Range(1, 7))
                {
                    Bed(room, x, 3);
                }

                Row(room, FurnitureKind.Sink, 9, 0);
                Row(room, FurnitureKind.Stove, 10, 0);
                Row(room, FurnitureKind.Fridge, 11, 0);
                Work(room, 10.5f, 1.5f, Facing.NorthEast);
                Sofa(room, 9, 3);
                Table(room, 10, 6);
                Row(room, FurnitureKind.Plant, 0, 6);
                break;
            case SiteKind.Motel:
                foreach (int x in new[] { 0, 2, 4, 6 })
                {
                    Bed(room, x, 0);
                    Put(room, FurnitureKind.Cabinet, x + 1, 0);
                }

                Bed(room, 2, 3);
                Bed(room, 4, 3);
                Counter(room, 8, 2, 2);
                Put(room, FurnitureKind.Television, 9, 0);
                SideSofa(room, 0, 3);
                Put(room, FurnitureKind.Plant, 11, 0);
                break;
            case SiteKind.Diner:
                Row(room, FurnitureKind.Stove, 1, 0, 2);
                Put(room, FurnitureKind.Fridge, 3, 0);
                Put(room, FurnitureKind.Sink, 4, 0);
                Put(room, FurnitureKind.Jukebox, 7, 0);
                Put(room, FurnitureKind.Plant, 9, 0);
                Counter(room, 1, 2, 3);
                Stools(room, 1, 3, 6);
                SideBooth(room, 0, 4);
                // A clear column past the end of the counter leads behind it.
                Table(room, 9, 2);
                Table(room, 9, 4);
                break;
            case SiteKind.Supermarket:
                Aisle(room, 0, 0, 4);
                Row(room, FurnitureKind.Fridge, 8, 0, 4);
                foreach (int y in new[] { 2, 4 })
                {
                    Aisle(room, 1, y, 2);
                    Aisle(room, 7, y, 2);
                }

                foreach (int x in new[] { 2, 6, 9 })
                {
                    Register(room, x, 6);
                }

                Work(room, 0.5f, 3.5f, Facing.NorthEast, Pose.Browse);
                Work(room, 11.5f, 3.5f, Facing.NorthEast, Pose.Browse);
                break;
            case SiteKind.GasStation:
                Aisle(room, 0, 0, 2);
                Row(room, FurnitureKind.Fridge, 4, 0, 2);
                Counter(room, 6, 2, 2);
                Aisle(room, 1, 3, 2);
                Put(room, FurnitureKind.Boxes, width - 1, 0);
                break;
            case SiteKind.Bar:
                Put(room, FurnitureKind.BottleShelf, 1, 0);
                Put(room, FurnitureKind.BottleShelf, 3, 0);
                Put(room, FurnitureKind.Jukebox, 6, 0);
                Counter(room, 1, 2, 2);
                Stools(room, 1, 3, 4);
                Put(room, FurnitureKind.PoolTable, 5, 3);
                // Either side of the pool table, taking a shot.
                Stand(room, 7.5f, 3.5f, Facing.NorthWest, Pose.Work);
                Stand(room, 5.5f, 5.5f, Facing.NorthEast, Pose.Work);
                Table(room, 7, 5);
                break;
            case SiteKind.Laundromat:
                foreach (int x in Enumerable.Range(1, 6))
                {
                    Put(room, FurnitureKind.Washer, x, 0);
                    Browse(room, x + 0.5f, 1.5f, Facing.NorthEast, Pose.Search);
                }

                foreach (int y in Enumerable.Range(2, 3))
                {
                    Put(room, FurnitureKind.Washer, 0, y, true);
                }

                Sofa(room, 3, 3);
                Table(room, 6, 4);
                Work(room, 1.5f, 2.5f, Facing.NorthWest);
                break;
            case SiteKind.PawnShop:
                Put(room, FurnitureKind.Goods, 0, 0);
                Put(room, FurnitureKind.Bookshelf, 2, 0);
                Put(room, FurnitureKind.Cabinet, 4, 0);
                Put(room, FurnitureKind.Television, 5, 0);
                Put(room, FurnitureKind.Boxes, 6, 0);
                Put(room, FurnitureKind.Goods, 0, 2, true);
                Put(room, FurnitureKind.Boxes, 6, 3);
                Counter(room, 2, 3, 1);
                Browse(room, 5.5f, 1.5f, Facing.NorthEast);
                Browse(room, 1.5f, 2.5f, Facing.NorthWest);
                Browse(room, 4.5f, 1.5f, Facing.NorthEast);
                break;
            case SiteKind.Hardware:
                Aisle(room, 0, 0, 2);
                Put(room, FurnitureKind.Workbench, 4, 0);
                Row(room, FurnitureKind.Boxes, 7, 0, 2);
                Aisle(room, 2, 3, 2);
                Counter(room, 7, 4, 1);
                Work(room, 4.5f, 1.5f, Facing.NorthEast, Pose.Hammer);
                break;
            case SiteKind.Convenience:
                Aisle(room, 0, 0, 2);
                Row(room, FurnitureKind.Fridge, 4, 0, 3);
                Put(room, FurnitureKind.Goods, 0, 2, true);
                Browse(room, 1.5f, 2.5f, Facing.NorthWest);
                Browse(room, 1.5f, 3.5f, Facing.NorthWest);
                Counter(room, 4, 3, 1);
                break;
            case SiteKind.Bank:
                Row(room, FurnitureKind.Cabinet, 0, 0, 2);
                Put(room, FurnitureKind.Vault, 6, 0);
                Desk(room, 2, 0);
                Put(room, FurnitureKind.Plant, 9, 0);
                Counter(room, 1, 3, 3);
                Sofa(room, 7, 5);
                Put(room, FurnitureKind.Plant, 0, 8);
                break;
            case SiteKind.PrintShop:
                Put(room, FurnitureKind.Press, 0, 0);
                Row(room, FurnitureKind.Boxes, 3, 0, 2);
                Put(room, FurnitureKind.Cabinet, 5, 0);
                Desk(room, 6, 0);
                Counter(room, 4, 4, 1);
                Work(room, 2.5f, 0.5f, Facing.NorthWest);
                Work(room, 1.0f, 2.5f, Facing.NorthEast);
                break;
            case SiteKind.AutoShop:
                Put(room, FurnitureKind.Workbench, 0, 0);
                Put(room, FurnitureKind.Workbench, 3, 0);
                Put(room, FurnitureKind.Lockers, 6, 0);
                Row(room, FurnitureKind.Boxes, 10, 0, 2);
                Put(room, FurnitureKind.CarLift, 2, 3);
                Put(room, FurnitureKind.CarLift, 7, 3);
                Work(room, 4.5f, 3.5f, Facing.NorthWest, Pose.Hammer);
                Work(room, 9.5f, 3.5f, Facing.NorthWest);
                Work(room, 3.0f, 5.5f, Facing.NorthEast);
                Work(room, 8.0f, 5.5f, Facing.NorthEast, Pose.Hammer);
                Work(room, 1.0f, 1.5f, Facing.NorthEast, Pose.Hammer);
                break;
            case SiteKind.Nightclub:
                Put(room, FurnitureKind.Speaker, 0, 0);
                Put(room, FurnitureKind.Jukebox, 2, 0);
                Put(room, FurnitureKind.Speaker, 4, 0);
                Put(room, FurnitureKind.BottleShelf, 6, 0);
                Put(room, FurnitureKind.BottleShelf, 8, 0);
                Counter(room, 6, 2, 2);
                Stools(room, 6, 3, 4);
                foreach (Vector2I tile in new Vector2I[] { new(2, 2), new(4, 2), new(2, 4), new(4, 4) })
                {
                    Put(room, FurnitureKind.DanceFloor, tile.X, tile.Y);
                    Stand(room, tile.X + 0.6f, tile.Y + 0.7f, Facing.SouthEast, Pose.Dance);
                    Stand(room, tile.X + 1.4f, tile.Y + 1.2f, Facing.SouthWest, Pose.Dance);
                }

                SideBooth(room, 0, 2);
                SideBooth(room, 0, 5);
                break;
            case SiteKind.TownHall:
                Put(room, FurnitureKind.Flag, 0, 0);
                Row(room, FurnitureKind.Cabinet, 1, 0, 2);
                Row(room, FurnitureKind.Cabinet, 9, 0, 2);
                Put(room, FurnitureKind.Flag, 11, 0);
                foreach (int x in new[] { 4, 6 })
                {
                    Put(room, FurnitureKind.LongTable, x, 4);
                    Chair(room, x, 3);
                    Chair(room, x + 1, 3);
                }

                Desk(room, 1, 5);
                Desk(room, 9, 5);
                Desk(room, 5, 0);
                Put(room, FurnitureKind.Plant, 0, 8);
                break;
            case SiteKind.PoliceStation:
                Put(room, FurnitureKind.Lockers, 0, 0);
                Put(room, FurnitureKind.Lockers, 2, 0);
                Row(room, FurnitureKind.Cabinet, 4, 0, 2);
                Put(room, FurnitureKind.Flag, 6, 0);
                Desk(room, 1, 2);
                Desk(room, 4, 2);
                Counter(room, 1, 5, 2);
                Lockup(room);
                break;
            case SiteKind.FireStation:
                foreach (int x in new[] { 0, 2, 4 })
                {
                    Put(room, FurnitureKind.Lockers, x, 0);
                    Work(room, x + 1f, 1.5f, Facing.NorthEast);
                }

                Row(room, FurnitureKind.Pole, 6, 2);
                foreach (int x in Enumerable.Range(8, 4))
                {
                    Bed(room, x, 0);
                }

                Put(room, FurnitureKind.LongTable, 4, 4);
                Chair(room, 4, 3);
                Chair(room, 5, 3);
                Put(room, FurnitureKind.Workbench, 0, 3, true);
                Row(room, FurnitureKind.Boxes, 11, 4);
                Sofa(room, 8, 5);
                break;
            case SiteKind.Church:
                Put(room, FurnitureKind.Altar, 3, 0);
                Put(room, FurnitureKind.Candles, 2, 0);
                Put(room, FurnitureKind.Candles, 5, 0);
                Put(room, FurnitureKind.Pulpit, 6, 1);
                Work(room, 4.0f, 1.4f, Facing.SouthWest, Pose.Talk);
                Work(room, 6.5f, 0.5f, Facing.SouthWest, Pose.Talk);
                foreach (int y in new[] { 3, 5, 7 })
                {
                    Pew(room, 1, y);
                    Pew(room, 5, y);
                }

                break;
            case SiteKind.School:
                Put(room, FurnitureKind.Lockers, 0, 0);
                Put(room, FurnitureKind.Bookshelf, 9, 0);
                Put(room, FurnitureKind.Desk, 4, 1);
                Work(room, 5.0f, 0.5f, Facing.SouthWest, Pose.Talk);
                Work(room, 7.5f, 1.5f, Facing.SouthWest, Pose.Talk);
                Work(room, 2.5f, 1.5f, Facing.SouthWest, Pose.Talk);
                foreach (int y in new[] { 2, 4, 6 })
                {
                    foreach (int x in new[] { 2, 4, 6, 8, 10 }.Where(x => y > 2 || x is not (4 or 6)))
                    {
                        Put(room, FurnitureKind.SchoolDesk, x, y);
                        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + 0.5f, y + 1.3f), Facing = Facing.NorthEast, Raise = 3, Pose = Pose.Read });
                    }
                }

                break;
            case SiteKind.Library:
                foreach (int x in new[] { 0, 2, 4, 6, 8 })
                {
                    Put(room, FurnitureKind.Bookshelf, x, 0);
                    Browse(room, x + 1f, 1.5f, Facing.NorthEast, Pose.Read);
                }

                Put(room, FurnitureKind.Bookshelf, 0, 2, true);
                Put(room, FurnitureKind.Bookshelf, 0, 5, true);
                foreach (int y in new[] { 3, 6 })
                {
                    Put(room, FurnitureKind.LongTable, 3, y);
                    Chair(room, 3, y - 1);
                    Chair(room, 4, y - 1);
                }

                Desk(room, 8, 4);
                break;
            case SiteKind.Clinic:
                foreach (int x in new[] { 0, 2, 4 })
                {
                    Put(room, FurnitureKind.HospitalBed, x, 0);
                    room.Spots.Add(new() { Use = SpotUse.Bed, Position = new(x + 0.5f, 1.1f), Raise = 8 });
                    Put(room, FurnitureKind.Cabinet, x + 1, 0);
                    Work(room, x + 1.5f, 1.5f, Facing.NorthWest);
                }

                Put(room, FurnitureKind.Sink, 10, 0);
                Desk(room, 7, 2);
                Sofa(room, 1, 4);
                Sofa(room, 7, 5);
                Put(room, FurnitureKind.Plant, 0, 7);
                break;
            case SiteKind.PostOffice:
                foreach (int x in new[] { 0, 2, 4 })
                {
                    Put(room, FurnitureKind.Sorter, x, 0);
                    Work(room, x + 1f, 1.5f, Facing.NorthEast, Pose.Browse);
                }

                Row(room, FurnitureKind.Boxes, 7, 0, 2);
                Counter(room, 2, 3, 2);
                break;
            case SiteKind.RadioStation:
                Put(room, FurnitureKind.Speaker, 0, 0);
                Put(room, FurnitureKind.Speaker, 5, 0);
                Sofa(room, 6, 0);
                Put(room, FurnitureKind.RadioDesk, 2, 1);
                Work(room, 3.0f, 2.5f, Facing.NorthEast, Pose.Talk);
                Desk(room, 6, 3);
                Desk(room, 2, 4);
                Row(room, FurnitureKind.Cabinet, 9, 0);
                break;
            case SiteKind.Newspaper:
                Put(room, FurnitureKind.Press, 0, 0);
                Put(room, FurnitureKind.Cabinet, 9, 0);
                Row(room, FurnitureKind.Boxes, 7, 0);
                foreach (int y in new[] { 1, 4 })
                {
                    Desk(room, 3, y);
                    Desk(room, 6, y);
                }

                Work(room, 1.0f, 2.5f, Facing.NorthEast);
                break;
            case SiteKind.Warehouse:
                Row(room, FurnitureKind.Boxes, 0, 0, 12);
                foreach (int y in new[] { 3, 5 })
                {
                    Row(room, FurnitureKind.Boxes, 2, y, 3);
                    Row(room, FurnitureKind.Boxes, 7, y, 3);
                    Work(room, 5.5f, y + 0.5f, Facing.NorthWest, Pose.Search);
                    Work(room, 10.5f, y + 0.5f, Facing.NorthWest, Pose.Search);
                }

                Put(room, FurnitureKind.Workbench, 0, 3, true);
                Work(room, 1.5f, 4.0f, Facing.NorthWest, Pose.Hammer);
                break;
            case SiteKind.Factory:
                foreach (int y in new[] { 1, 5 })
                {
                    foreach (int x in new[] { 1, 5, 9 })
                    {
                        Put(room, FurnitureKind.Machine, x, y);
                        Work(room, x + 1f, y + 2.5f, Facing.NorthEast);
                        Work(room, x + 2.5f, y + 1f, Facing.NorthWest);
                    }
                }

                Row(room, FurnitureKind.Boxes, 11, 0);
                break;
            default:
                Sanctum(room);
                break;
        }
    }

    private void Home(RoomPlan room, int beds)
    {
        foreach (int x in Enumerable.Range(0, beds))
        {
            Bed(room, x, 0);
        }

        Put(room, FurnitureKind.Fridge, room.Width - 1, 0);
        Sofa(room, beds, 0);
        // The stove goes beside the fridge where there is space, and on the side wall where there is not.
        if (beds + 3 < room.Width)
        {
            Put(room, FurnitureKind.Stove, room.Width - 2, 0);
            Work(room, room.Width - 1.5f, 1.5f, Facing.NorthEast);
        }
        else
        {
            Put(room, FurnitureKind.Stove, 0, 4, true);
            Work(room, 1.5f, 4.5f, Facing.NorthWest);
        }

        Put(room, FurnitureKind.Television, 0, 3, true);
        if (beds + 3 < room.Width)
        {
            Put(room, FurnitureKind.Plant, 0, 4);
        }
        Put(room, FurnitureKind.Sink, 0, 5, true);
        Put(room, FurnitureKind.Rug, 2, 2);
        Table(room, room.Width - 3, 3);
        Stand(room, 2.5f, 3.5f, Facing.SouthWest);
    }

    private void Lockup(RoomPlan room)
    {
        // Three cells' width of bars shut off the far corner.
        int left = room.Width - 5;
        foreach (int y in Enumerable.Range(0, 3))
        {
            Put(room, FurnitureKind.Bars, left, y, true);
        }

        foreach (int x in Enumerable.Range(left + 1, 4))
        {
            Put(room, FurnitureKind.Bars, x, 3);
        }

        Put(room, FurnitureKind.Bed, room.Width - 1, 0);
        foreach (Vector2 place in new Vector2[] { new(1.5f, 0.8f), new(2.9f, 0.8f), new(1.5f, 2.1f), new(2.9f, 2.1f), new(4.4f, 2.4f), new(2.2f, 1.5f), new(3.6f, 1.6f), new(4.4f, 1.2f) })
        {
            room.Spots.Add(new() { Use = SpotUse.Cell, Position = new(left + place.X, place.Y), Facing = Facing.SouthWest });
        }
    }

    private void Sanctum(RoomPlan room)
    {
        Put(room, FurnitureKind.Bookshelf, 0, 0);
        Put(room, FurnitureKind.Armchair, 3, 0);
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(3.5f, 0.65f), Raise = 6 });
        Put(room, FurnitureKind.Candles, 4, 0);
        Put(room, FurnitureKind.Altar, 5, 0);
        Put(room, FurnitureKind.Candles, 7, 0);
        foreach (int x in Enumerable.Range(9, 3))
        {
            Bed(room, x, 0);
        }

        foreach (int y in new[] { 1, 3, 5, 7 })
        {
            Put(room, FurnitureKind.Bed, 0, y, true);
            room.Spots.Add(new() { Use = SpotUse.Bed, Position = new(1.1f, y + 0.5f), Facing = Facing.SouthEast, Raise = 8 });
        }

        room.Circle = new(4, 2);
        Vector2 middle = new(6f, 4f);
        foreach (int place in Enumerable.Range(0, 10))
        {
            float angle = (place + 0.5f) * Mathf.Tau / 10;
            Vector2 at = middle + (Vector2.FromAngle(angle) * 2.2f);
            Vector2 toward = middle - at;
            Facing facing = Math.Abs(toward.X) > Math.Abs(toward.Y)
                ? toward.X > 0 ? Facing.SouthEast : Facing.NorthWest
                : toward.Y > 0 ? Facing.SouthWest : Facing.NorthEast;
            room.Spots.Add(new() { Use = SpotUse.Circle, Position = at, Facing = facing });
        }

        Sofa(room, 9, 3);
        Table(room, 10, 6);
        Stand(room, 6.0f, 1.5f, Facing.SouthWest);
    }

    private void Put(RoomPlan room, FurnitureKind kind, int x, int y, bool turned = false)
        => room.Furnishings.Add(new() { Kind = kind, Cell = new(x, y), Turned = turned });

    private void Row(RoomPlan room, FurnitureKind kind, int x, int y, int count = 1)
    {
        foreach (int column in Enumerable.Range(x, count))
        {
            Put(room, kind, column, y);
        }
    }

    private void Stand(RoomPlan room, float x, float y, Facing facing, Pose pose = Pose.None)
        => room.Spots.Add(new() { Use = SpotUse.Stand, Position = new(x, y), Facing = facing, Pose = pose });

    private void Work(RoomPlan room, float x, float y, Facing facing, Pose pose = Pose.Work)
        => room.Spots.Add(new() { Use = SpotUse.Work, Position = new(x, y), Facing = facing, Pose = pose });

    private void Browse(RoomPlan room, float x, float y, Facing facing, Pose pose = Pose.None)
        => room.Spots.Add(new() { Use = SpotUse.Browse, Position = new(x, y), Facing = facing, Pose = pose });

    private void Bed(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Bed, x, y);
        room.Spots.Add(new() { Use = SpotUse.Bed, Position = new(x + 0.5f, y + 1.1f), Raise = 8 });
    }

    private void Sofa(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Sofa, x, y);
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + 0.65f, y + 0.65f), Raise = 6 });
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + 1.35f, y + 0.65f), Raise = 6 });
    }

    private void SideSofa(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Sofa, x, y, true);
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + 0.65f, y + 0.65f), Facing = Facing.SouthEast, Raise = 6 });
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + 0.65f, y + 1.35f), Facing = Facing.SouthEast, Raise = 6 });
    }

    private void SideBooth(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Booth, x, y, true);
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + 0.6f, y + 0.6f), Facing = Facing.SouthEast, Raise = 6 });
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + 0.6f, y + 1.4f), Facing = Facing.SouthEast, Raise = 6 });
        Put(room, FurnitureKind.Table, x + 1, y);
    }

    private void Chair(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Chair, x, y);
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + 0.5f, y + 0.55f), Raise = 5, AtTable = true });
    }

    private void Table(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Table, x, y);
        Chair(room, x, y - 1);
        Put(room, FurnitureKind.Chair, x - 1, y, true);
        room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x - 0.45f, y + 0.5f), Facing = Facing.SouthEast, Raise = 5, AtTable = true });
    }

    private void Stools(RoomPlan room, int x, int y, int count)
    {
        foreach (int column in Enumerable.Range(x, count))
        {
            Put(room, FurnitureKind.Stool, column, y);
            room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(column + 0.5f, y + 0.55f), Facing = Facing.NorthEast, Raise = 8 });
        }
    }

    private void Pew(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Pew, x, y);
        foreach (int place in Enumerable.Range(0, 3))
        {
            room.Spots.Add(new() { Use = SpotUse.Seat, Position = new(x + place + 0.5f, y + 0.5f), Facing = Facing.NorthEast, Raise = 5 });
        }
    }

    // A desk's user sits at its open side, facing the screen.
    private void Desk(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Desk, x, y);
        Put(room, FurnitureKind.DeskStool, x + 1, y + 1);
        room.Spots.Add(new() { Use = SpotUse.Work, Position = new(x + 1.5f, y + 1.25f), Facing = Facing.NorthEast, Pose = Pose.Type, Sits = true, Raise = 5 });
    }

    // Counters run along X, served from behind and queued at in front.
    private void Counter(RoomPlan room, int x, int y, int count)
    {
        foreach (int place in Enumerable.Range(0, count))
        {
            int column = x + (place * 2);
            Put(room, FurnitureKind.Counter, column, y);
            Work(room, column + 1f, y - 0.4f, Facing.SouthWest);
            Browse(room, column + 1f, y + 1.5f, Facing.NorthEast, Pose.Offer);
        }
    }

    private void Register(RoomPlan room, int x, int y)
    {
        Put(room, FurnitureKind.Register, x, y);
        Work(room, x + 0.5f, y - 0.4f, Facing.SouthWest);
        Browse(room, x + 0.5f, y + 1.5f, Facing.NorthEast, Pose.Offer);
    }

    private void Aisle(RoomPlan room, int x, int y, int count)
    {
        foreach (int place in Enumerable.Range(0, count))
        {
            int column = x + (place * 2);
            Put(room, FurnitureKind.Goods, column, y);
            Browse(room, column + 0.5f, y + 1.5f, Facing.NorthEast);
            Browse(room, column + 1.5f, y + 1.5f, Facing.NorthEast);
        }
    }
}
