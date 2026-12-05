namespace Markwardt.CultManager;

/// <summary>
/// Fills a room of any size with what its use calls for. Nothing is put where it would block a way, so every
/// place in the room can be walked to from its doorways.
/// </summary>
internal interface IRoomFurnisher
{
    /// <summary>
    /// Puts furniture and places for people into a room.
    /// </summary>
    /// <param name="nook">The room.</param>
    void Furnish(Nook nook);
}

/// <inheritdoc />
internal sealed class RoomFurnisher : IRoomFurnisher
{
    private readonly Vector2I[] beside = [Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up];

    /// <inheritdoc />
    public void Furnish(Nook nook)
    {
        // Positions from here on are in cells from the room's own back corner.
        int width = nook.Width;
        int depth = nook.Depth;
        switch (nook.Room.Use)
        {
            case RoomUse.Lobby:
                Put(nook, FurnitureKind.Plant, 0, 0);
                if (width >= 4)
                {
                    Sofa(nook, 1, 0);
                    Put(nook, FurnitureKind.Rug, (width / 2) - 1, (depth / 2) - 1);
                }

                Right(width, x => Armchair(nook, x, 0));
                Stand(nook, 0.5f, depth - 1.5f, Facing.SouthEast);
                Stand(nook, width - 0.5f, depth - 1.5f, Facing.NorthWest);
                Stand(nook, (width / 2) + 0.5f, (depth / 2) + 0.5f, Facing.SouthWest);
                break;
            case RoomUse.Corridor:
                Right(width, x => Put(nook, FurnitureKind.Plant, x, 0));
                foreach (int x in Every(2, width - 1, 3))
                {
                    Stand(nook, x + 0.5f, 0.5f, Facing.SouthWest);
                }

                break;
            case RoomUse.Unit:
                Left(width, x => Bed(nook, x, 0));
                Put(nook, FurnitureKind.Cabinet, 1, 0);
                if (width >= 3)
                {
                    Right(width, x => Put(nook, FurnitureKind.Television, x, 0));
                    Put(nook, FurnitureKind.Rug, width - 2, 1);
                }

                _ = Armchair(nook, width - 1, depth - 2) || Armchair(nook, 0, depth - 2) || Armchair(nook, width - 1, 1);
                Stand(nook, width - 0.5f, depth - 0.5f, Facing.NorthWest);
                break;
            case RoomUse.Flat:
                Left(width, x => Bed(nook, x, 0));
                Right(width, x => Put(nook, FurnitureKind.Fridge, x, 0));
                Right(width, x => Stove(nook, x, 0));
                Left(width, x => Armchair(nook, x, 0));
                _ = Table(nook, width - 1, depth - 1) || Table(nook, width - 1, 1) || Table(nook, 2, depth - 1);
                Stand(nook, 1.5f, depth - 0.5f, Facing.SouthWest);
                break;
            case RoomUse.Shrine:
                Left(width, x => Bed(nook, x, 0));
                Left(width, x => Put(nook, FurnitureKind.Candles, x, 0));
                _ = width >= 4 && Left(width, x => Put(nook, FurnitureKind.Altar, x, 0));
                Left(width, x => Armchair(nook, x, 0));
                Left(width, x => Put(nook, FurnitureKind.Candles, x, 0));
                Ring(nook, nook.Room.Area.Size / 2, (Math.Min(width, depth) / 2f) - 0.5f, 6);
                Stand(nook, width - 0.5f, depth - 0.5f, Facing.NorthWest);
                break;
            case RoomUse.Sanctum:
                Sanctum(nook);
                break;
            case RoomUse.Dorm:
                foreach (int y in Every(0, depth - 2, 3))
                {
                    foreach (int x in Every(0, width, 2))
                    {
                        Bed(nook, x, y);
                    }
                }

                Stand(nook, width - 0.5f, depth - 0.5f, Facing.NorthWest);
                break;
            case RoomUse.Ritual:
                Left(width, x => Put(nook, FurnitureKind.Candles, x, 0));
                Put(nook, FurnitureKind.Altar, (width / 2) - 1, 0);
                Right(width, x => Put(nook, FurnitureKind.Candles, x, 0));
                if (width >= 6 && depth >= 6)
                {
                    Circle(nook, new((width - 4) / 2, (depth - 4) / 2));
                }
                else
                {
                    Ring(nook, new Vector2(width / 2f, depth / 2f), (Math.Min(width, depth) / 2f) - 0.5f, 6);
                }

                break;
            case RoomUse.Living:
                _ = Sofa(nook, 1, 0) || Left(width, x => Sofa(nook, x, 0));
                _ = Put(nook, FurnitureKind.Television, 0, depth - 2, true) || Right(width, x => Put(nook, FurnitureKind.Television, x, 0));
                Right(width, x => Put(nook, FurnitureKind.Plant, x, 0));
                _ = Table(nook, width - 1, depth - 1) || Table(nook, 1, depth - 1);
                if (width >= 4)
                {
                    Put(nook, FurnitureKind.Rug, 1, depth - 2);
                }

                Stand(nook, (width / 2) + 0.5f, (depth / 2) + 0.5f, Facing.SouthWest);
                Stand(nook, 0.5f, depth - 0.5f, Facing.SouthEast);
                break;
            case RoomUse.Kitchen:
                Right(width, x => Stove(nook, x, 0));
                Right(width, x => Put(nook, FurnitureKind.Fridge, x, 0));
                Left(width, x => Put(nook, FurnitureKind.Sink, x, 0));
                _ = Table(nook, width - 1, depth - 1) || Table(nook, 1, depth - 1);
                break;
            case RoomUse.Bedroom:
                int beds = 0;
                foreach (int x in Enumerable.Range(0, width).OrderBy(x => x % 2))
                {
                    beds += beds < nook.Room.Beds && Bed(nook, x, 0) ? 1 : 0;
                }

                Right(width, x => Put(nook, FurnitureKind.Cabinet, x, 0));
                break;
            case RoomUse.Washroom:
                Left(width, x => Put(nook, FurnitureKind.Washer, x, 0));
                Left(width, x => Put(nook, FurnitureKind.Sink, x, 0));
                Stand(nook, 1.5f, 1.5f, Facing.NorthEast);
                break;
            case RoomUse.Dining:
                foreach (int x in Every(1, width - 4, 2))
                {
                    Serve(nook, x, 1);
                }

                // Seats first: the jukebox then goes wherever it does not shut off the way behind the counter.
                SideBooth(nook, 0, depth - 2);
                Table(nook, width - 1, 1);
                Table(nook, width - 1, depth - 2);
                _ = Table(nook, width - 4, depth - 1) || Table(nook, width - 3, depth - 1);
                Right(width, x => Put(nook, FurnitureKind.Jukebox, x, 0));
                break;
            case RoomUse.Barroom:
                foreach (int x in new[] { 1, 3 })
                {
                    Serve(nook, x, 2);
                }

                if (Put(nook, FurnitureKind.PoolTable, width - 3, 1))
                {
                    // Either side of the pool table, taking a shot.
                    Stand(nook, width - 0.5f, 1.5f, Facing.NorthWest, Pose.Work);
                    Stand(nook, width - 2.5f, 3.5f, Facing.NorthEast, Pose.Work);
                }

                Table(nook, width - 1, depth - 1);
                Put(nook, FurnitureKind.BottleShelf, 3, 0);
                Put(nook, FurnitureKind.BottleShelf, 0, 0);
                Right(width, x => Put(nook, FurnitureKind.Jukebox, x, 0));
                break;
            case RoomUse.Servery:
                Put(nook, FurnitureKind.BottleShelf, 0, 0, true);
                foreach (int x in Every(1, width - 2, 2))
                {
                    Serve(nook, x, 1);
                }

                break;
            case RoomUse.Dance:
                Right(width, x => Put(nook, FurnitureKind.Speaker, x, 0));
                Put(nook, FurnitureKind.Speaker, width - 1, depth - 2);
                foreach (int y in Every(1, depth - 2, 2))
                {
                    foreach (int x in Every(2, width - 2, 2))
                    {
                        Put(nook, FurnitureKind.DanceFloor, x, y);
                        Stand(nook, x + 0.6f, y + 0.7f, Facing.SouthEast, Pose.Dance);
                        Stand(nook, x + 1.4f, y + 1.2f, Facing.SouthWest, Pose.Dance);
                    }
                }

                SideBooth(nook, 0, 0);
                SideBooth(nook, 0, 3);
                break;
            case RoomUse.Shop:
                _ = Counter(nook, width - 3, depth - 3) || Counter(nook, 1, depth - 3);
                Right(width, x => Put(nook, FurnitureKind.Cabinet, x, 0));
                foreach (int y in Every(0, depth - 2, 2))
                {
                    foreach (int x in Every(0, width - 1, 3))
                    {
                        Aisle(nook, x, y);
                    }
                }

                break;
            case RoomUse.Market:
                foreach (int x in Every(2, width - 1, 4))
                {
                    Register(nook, x, depth - 3);
                }

                foreach (int x in Every(width - 4, width, 1))
                {
                    Put(nook, FurnitureKind.Fridge, x, 0);
                }

                foreach (int y in Every(0, depth - 4, 2))
                {
                    foreach (int x in Every(1, width - 2, 3))
                    {
                        Aisle(nook, x, y);
                    }
                }

                Work(nook, 0.5f, 3.5f, Facing.NorthEast, Pose.Browse);
                Work(nook, width - 0.5f, 3.5f, Facing.NorthEast, Pose.Browse);
                break;
            case RoomUse.Laundry:
                foreach (int x in Every(1, width - 1, 1))
                {
                    if (Put(nook, FurnitureKind.Washer, x, 0))
                    {
                        Browse(nook, x + 0.5f, 1.5f, Facing.NorthEast, Pose.Search);
                    }
                }

                Work(nook, 1.5f, 2.5f, Facing.NorthWest);
                Put(nook, FurnitureKind.Washer, 0, 2, true);
                Put(nook, FurnitureKind.Washer, 0, 3, true);
                Sofa(nook, 3, depth - 2);
                Table(nook, width - 1, depth - 2);
                break;
            case RoomUse.Store:
                foreach (int x in Every(0, width, 2))
                {
                    Put(nook, FurnitureKind.Boxes, x, 0);
                }

                Put(nook, FurnitureKind.Boxes, width - 1, depth - 1);
                Work(nook, 0.5f, depth - 0.5f, Facing.NorthEast, Pose.Search);
                Stand(nook, width - 1.5f, depth - 0.5f, Facing.NorthEast);
                break;
            case RoomUse.Racks:
                foreach (int y in Every(0, depth - 1, 2))
                {
                    foreach (int x in Every(1, width, 1).Where(x => x % 4 != 0))
                    {
                        Put(nook, FurnitureKind.Boxes, x, y);
                    }
                }

                foreach (int y in Every(1, depth, 2).Take(4))
                {
                    Work(nook, 1.5f, y + 0.5f, Facing.NorthEast, Pose.Search);
                    Work(nook, width - 1.5f, y + 0.5f, Facing.NorthEast, Pose.Search);
                }

                break;
            case RoomUse.Office:
                foreach (int y in Every(0, depth - 2, 3))
                {
                    foreach (int x in Every(0, width - 1, 3))
                    {
                        Desk(nook, x, y);
                    }
                }

                Right(width, x => Put(nook, FurnitureKind.Cabinet, x, 0));
                _ = Chair(nook, width - 1, depth - 1, false) || Chair(nook, 0, depth - 1, false);
                Stand(nook, (width / 2) + 0.5f, depth - 0.5f, Facing.NorthEast);
                break;
            case RoomUse.Workshop:
                foreach (int x in Every(0, width - 1, 3))
                {
                    if (Put(nook, FurnitureKind.Workbench, x, 0))
                    {
                        Work(nook, x + 1f, 1.5f, Facing.NorthEast, Pose.Hammer);
                    }
                }

                Put(nook, FurnitureKind.Boxes, width - 1, depth - 1);
                Stand(nook, 0.5f, depth - 0.5f, Facing.NorthEast);
                break;
            case RoomUse.Garage:
                Left(width, x => Put(nook, FurnitureKind.Workbench, x, 0));
                Right(width, x => Put(nook, FurnitureKind.Lockers, x, 0));
                foreach (int y in Every(2, depth - 2, 3))
                {
                    foreach (int x in Every(1, width - 2, 4))
                    {
                        if (Put(nook, FurnitureKind.CarLift, x, y))
                        {
                            Work(nook, x + 2.5f, y + 0.5f, Facing.NorthWest, Pose.Hammer);
                            Work(nook, x + 1f, y + 2.5f, Facing.NorthEast);
                        }
                    }
                }

                break;
            case RoomUse.Counters:
                foreach (int x in Every(1, width - 2, 3))
                {
                    Counter(nook, x, 1);
                }

                Right(width, x => Put(nook, FurnitureKind.Plant, x, 0));
                _ = Sofa(nook, width - 3, depth - 1) || Sofa(nook, width - 3, depth - 2);
                _ = Chair(nook, 0, depth - 1, false);
                Stand(nook, width - 0.5f, depth - 1.5f, Facing.NorthWest);
                break;
            case RoomUse.Vault:
                Put(nook, FurnitureKind.Vault, 0, 0);
                foreach (int x in Every(2, width, 1))
                {
                    Put(nook, FurnitureKind.Cabinet, x, 0);
                }

                Work(nook, 1.5f, 1.5f, Facing.NorthEast, Pose.Search);
                break;
            case RoomUse.Chief:
                Put(nook, FurnitureKind.Flag, 0, 0);
                _ = Desk(nook, (width / 2) - 1, 0) || Left(width, x => Desk(nook, x, 0));
                Right(width, x => Put(nook, FurnitureKind.Flag, x, 0));
                Right(width, x => Put(nook, FurnitureKind.Cabinet, x, 0));
                _ = Sofa(nook, 0, depth - 1) || Sofa(nook, width - 2, depth - 1);
                Stand(nook, width - 0.5f, depth - 0.5f, Facing.NorthWest);
                break;
            case RoomUse.Council:
                Left(width, x => Put(nook, FurnitureKind.Flag, x, 0));
                Right(width, x => Put(nook, FurnitureKind.Cabinet, x, 0));
                foreach (int y in Every(2, depth - 1, 3))
                {
                    foreach (int x in Every(1, width - 2, 3))
                    {
                        LongTable(nook, x, y);
                    }
                }

                Work(nook, width - 1.5f, 0.5f, Facing.SouthWest, Pose.Talk);
                break;
            case RoomUse.Cells:
                Lockup(nook);
                break;
            case RoomUse.Lockers:
                foreach (int x in Every(0, width - 1, 3))
                {
                    if (Put(nook, FurnitureKind.Lockers, x, 0))
                    {
                        Work(nook, x + 1f, 1.5f, Facing.NorthEast);
                    }
                }

                _ = Sofa(nook, width - 3, depth - 1) || Sofa(nook, 0, depth - 2);
                Stand(nook, width - 0.5f, depth - 0.5f, Facing.NorthWest);
                break;
            case RoomUse.Bay:
                foreach (int x in Every(0, width - 1, 3))
                {
                    Put(nook, FurnitureKind.Lockers, x, 0);
                }

                Put(nook, FurnitureKind.Pole, 1, depth / 2);
                Put(nook, FurnitureKind.Workbench, width - 1, depth / 2, true);
                Put(nook, FurnitureKind.Boxes, width - 1, depth - 2);
                foreach (int x in Every(2, width - 2, 2))
                {
                    Work(nook, x + 0.5f, (depth / 2) - 0.5f, Facing.NorthEast);
                    Work(nook, x + 0.5f, depth - 2.5f, Facing.SouthWest, Pose.Hammer);
                }

                break;
            case RoomUse.Bunks:
                foreach (int y in Every(0, depth - 1, 3))
                {
                    foreach (int x in Every(0, width, 2))
                    {
                        Bed(nook, x, y);
                    }
                }

                Stand(nook, width - 1.5f, depth - 0.5f, Facing.NorthWest);
                break;
            case RoomUse.Mess:
                Right(width, x => Stove(nook, x, 0));
                Right(width, x => Put(nook, FurnitureKind.Fridge, x, 0));
                Left(width, x => Put(nook, FurnitureKind.Sink, x, 0));
                _ = LongTable(nook, (width / 2) - 1, depth - 2) || LongTable(nook, 1, 2);
                _ = Sofa(nook, 0, depth - 1) || Table(nook, width - 1, depth - 1);
                break;
            case RoomUse.Sanctuary:
                Sanctuary(nook);
                break;
            case RoomUse.Camp:
                Bed(nook, 0, 0);
                Put(nook, FurnitureKind.Boxes, width - 1, 0);
                Stand(nook, width - 0.5f, depth - 1.5f, Facing.NorthWest);
                break;
            case RoomUse.Screen:
                Put(nook, FurnitureKind.Screen, (width - 3) / 2, 0);
                Put(nook, FurnitureKind.Speaker, 0, 0);
                Put(nook, FurnitureKind.Speaker, width - 1, 0);
                // An aisle down the middle, between the two halves of each row.
                foreach (int y in Every(2, depth - 1, 2))
                {
                    Pew(nook, 0, y);
                    Pew(nook, width - 3, y);
                }

                break;
            case RoomUse.Weights:
                foreach (int x in Every(0, width - 1, 3))
                {
                    if (Put(nook, FurnitureKind.WeightBench, x, 1))
                    {
                        Exercise(nook, x + 0.5f, 2.5f, Facing.NorthEast, Pose.Hammer);
                        Exercise(nook, x + 1.5f, 2.5f, Facing.NorthEast, Pose.Cheer);
                    }
                }

                foreach (int x in Every(1, width - 2, 3))
                {
                    Put(nook, FurnitureKind.Rug, x, depth - 2);
                    Exercise(nook, x + 1f, depth - 1f, Facing.SouthWest, Pose.Dance);
                }

                Work(nook, width - 0.5f, 0.5f, Facing.SouthWest, Pose.Talk);
                break;
            case RoomUse.Classroom:
                Work(nook, (width / 2) + 0.5f, 0.5f, Facing.SouthWest, Pose.Talk);
                Left(width, x => Put(nook, FurnitureKind.Bookshelf, x, 0));
                foreach (int y in Every(1, depth - 1, 2))
                {
                    foreach (int x in Every(0, width, 2))
                    {
                        Place(nook, [Piece(nook, FurnitureKind.SchoolDesk, x, y)], [At(nook, SpotUse.Seat, x + 0.5f, y + 1.3f, Facing.NorthEast, Pose.Read, raise: 3)]);
                    }
                }

                break;
            case RoomUse.Stacks:
                foreach (int y in Every(0, depth - 1, 2))
                {
                    foreach (int x in Every(0, width - 1, 3))
                    {
                        Place(nook, [Piece(nook, FurnitureKind.Bookshelf, x, y)], [At(nook, SpotUse.Browse, x + 1f, y + 1.5f, Facing.NorthEast, Pose.Read)]);
                    }
                }

                Work(nook, width - 0.5f, depth - 0.5f, Facing.NorthEast, Pose.Browse);
                break;
            case RoomUse.Reading:
                foreach (int y in Every(1, depth - 1, 3))
                {
                    foreach (int x in Every(1, width - 3, 3))
                    {
                        LongTable(nook, x, y);
                    }
                }

                _ = Desk(nook, width - 2, 0) || Desk(nook, width - 2, depth - 3);
                Left(width, x => Put(nook, FurnitureKind.Bookshelf, x, 0));
                break;
            case RoomUse.Exam:
                SickBed(nook, 0);
                Put(nook, FurnitureKind.Cabinet, 1, 0);
                Right(width, x => Put(nook, FurnitureKind.Sink, x, 0));
                Work(nook, 1.5f, 1.5f, Facing.NorthWest);
                _ = Desk(nook, width - 2, 0) || Desk(nook, width - 2, 1);
                _ = Chair(nook, width - 1, depth - 1, false) || Chair(nook, 0, depth - 1, false);
                break;
            case RoomUse.Ward:
                foreach (int x in Every(0, width, 2))
                {
                    SickBed(nook, x);
                }

                foreach (int x in Every(1, width, 2))
                {
                    Put(nook, FurnitureKind.Cabinet, x, 0);
                    Work(nook, x + 0.5f, 1.5f, Facing.NorthWest);
                }

                _ = Chair(nook, width - 1, depth - 1, false);
                break;
            case RoomUse.Waiting:
                _ = Counter(nook, 1, 1) || Desk(nook, 0, 0);
                Right(width, x => Put(nook, FurnitureKind.Plant, x, 0));
                foreach (int x in Every(width - 3, 0, -3).Take(2))
                {
                    _ = Sofa(nook, x, depth - 2) || Sofa(nook, x, 0);
                }

                _ = Chair(nook, 0, depth - 1, false);
                Stand(nook, (width / 2) + 0.5f, depth - 0.5f, Facing.NorthEast);
                break;
            case RoomUse.Studio:
                Put(nook, FurnitureKind.Speaker, 0, 0);
                Right(width, x => Put(nook, FurnitureKind.Speaker, x, 0));
                Place(nook, [Piece(nook, FurnitureKind.RadioDesk, (width / 2) - 1, 1)], [At(nook, SpotUse.Work, width / 2, 2.5f, Facing.NorthEast, Pose.Talk)]);
                _ = Sofa(nook, width - 2, depth - 1) || Sofa(nook, 0, depth - 1);
                break;
            case RoomUse.Press:
                if (Put(nook, FurnitureKind.Press, 0, 0))
                {
                    Work(nook, 2.5f, 0.5f, Facing.NorthWest);
                    Work(nook, 1f, 2.5f, Facing.NorthEast);
                }

                Right(width, x => Put(nook, FurnitureKind.Cabinet, x, 0));
                Put(nook, FurnitureKind.Boxes, width - 1, depth - 2);
                break;
            case RoomUse.Sorting:
                foreach (int x in Every(0, width - 1, 2))
                {
                    if (Put(nook, FurnitureKind.Sorter, x, 0))
                    {
                        Work(nook, x + 1f, 1.5f, Facing.NorthEast, Pose.Browse);
                    }
                }

                Put(nook, FurnitureKind.Boxes, width - 1, depth - 1);
                break;
            case RoomUse.Machines:
                foreach (int y in Every(1, depth - 2, 4))
                {
                    foreach (int x in Every(1, width - 2, 4))
                    {
                        if (Put(nook, FurnitureKind.Machine, x, y))
                        {
                            Work(nook, x + 1f, y + 2.5f, Facing.NorthEast);
                            Work(nook, x + 2.5f, y + 1f, Facing.NorthWest);
                        }
                    }
                }

                Put(nook, FurnitureKind.Boxes, width - 1, 0);
                break;
            default:
                break;
        }
    }

    private void Sanctum(Nook nook)
    {
        int width = nook.Width;
        Left(width, x => Bed(nook, x, 0));
        Left(width, x => Put(nook, FurnitureKind.Bookshelf, x, 0));
        Left(width, x => Put(nook, FurnitureKind.Candles, x, 0));
        Left(width, x => Put(nook, FurnitureKind.Altar, x, 0));
        Left(width, x => Put(nook, FurnitureKind.Candles, x, 0));
        Left(width, x => Armchair(nook, x, 0));
        Circle(nook, new((width - 4) / 2, Math.Max(2, (nook.Depth - 4) / 2)));
        _ = Sofa(nook, width - 2, nook.Depth - 1) || Sofa(nook, width - 2, nook.Depth - 2);
        Table(nook, 1, nook.Depth - 1);
        // A long hall has pews behind the circle.
        foreach (int y in Every(Math.Max(2, (nook.Depth - 4) / 2) + 4, nook.Depth - 2, 2).Where(_ => nook.Depth >= 12))
        {
            Pew(nook, 0, y);
            Pew(nook, width - 3, y);
        }
        Stand(nook, (width / 2) + 0.5f, 1.5f, Facing.SouthWest);
    }

    // The painted circle is four cells across; its places ring its middle.
    private void Circle(Nook nook, Vector2I corner)
    {
        nook.Floor.Circle = nook.Room.Area.Position + corner;
        Ring(nook, corner + new Vector2(2, 2), Math.Min(2.2f, (Math.Min(nook.Width, nook.Depth) / 2f) - 0.3f), 10);
    }

    private void Ring(Nook nook, Vector2 middle, float radius, int places)
    {
        foreach (int place in Enumerable.Range(0, places))
        {
            float angle = (place + 0.5f) * Mathf.Tau / places;
            Vector2 at = middle + (Vector2.FromAngle(angle) * radius);
            Vector2 toward = middle - at;
            Place(nook, [], [At(nook, SpotUse.Circle, at.X, at.Y, toward.ToFacing())]);
        }
    }

    private void Sanctuary(Nook nook)
    {
        int width = nook.Width;
        Put(nook, FurnitureKind.Altar, (width / 2) - 1, 0);
        Put(nook, FurnitureKind.Candles, (width / 2) - 2, 0);
        Put(nook, FurnitureKind.Candles, (width / 2) + 1, 0);
        Put(nook, FurnitureKind.Pulpit, width - 2, 1);
        Work(nook, (width / 2) + 0.5f, 1.4f, Facing.SouthWest, Pose.Talk);
        Work(nook, width - 1.5f, 0.5f, Facing.SouthWest, Pose.Talk);
        foreach (int y in Every(3, nook.Depth - 1, 2))
        {
            Pew(nook, 0, y);
            Pew(nook, width - 3, y);
        }
    }

    // Shut in on every side, so nothing in it need be walked to.
    private void Lockup(Nook nook)
    {
        nook.Floor.Furnishings.Add(Piece(nook, FurnitureKind.Bed, nook.Width - 1, 0));
        foreach (Vector2 place in new Vector2[] { new(0.8f, 0.8f), new(2.2f, 0.8f), new(0.8f, 2.2f), new(2.2f, 2.2f), new(3.7f, 2.4f), new(1.5f, 1.5f), new(2.9f, 1.6f), new(3.7f, 1.2f), new(1.5f, 3.5f), new(3.4f, 3.8f) })
        {
            nook.Floor.Spots.Add(At(nook, SpotUse.Cell, place.X, place.Y, Facing.SouthWest));
        }
    }

    private IEnumerable<int> Every(int from, int before, int step)
    {
        for (int i = from; step > 0 ? i < before : i >= before; i += step)
        {
            yield return i;
        }
    }

    // The first column that will take something, from the left or from the right.
    private bool Left(int width, Func<int, bool> place)
        => Enumerable.Range(0, width).Any(place);

    private bool Right(int width, Func<int, bool> place)
        => Enumerable.Range(0, width).Reverse().Any(place);

    private Furnishing Piece(Nook nook, FurnitureKind kind, int x, int y, bool turned = false)
        => new() { Kind = kind, Cell = nook.Room.Area.Position + new Vector2I(x, y), Turned = turned };

    private Spot At(Nook nook, SpotUse use, float x, float y, Facing facing, Pose pose = Pose.None, bool sits = false, bool atTable = false, int raise = 0)
        => new() { Floor = nook.Level, Use = use, Position = nook.Room.Area.Position + new Vector2(x, y), Facing = facing, Pose = pose, Sits = sits, AtTable = atTable, Raise = raise };

    // Takes everything or nothing: furniture must stand clear within the room, and leave every part of it and
    // every place in it still to be walked to.
    private bool Place(Nook nook, IReadOnlyList<Furnishing> pieces, IReadOnlyList<Spot> spots)
    {
        Rect2I area = nook.Room.Area;
        HashSet<Vector2I> solid = [];
        foreach (Furnishing piece in pieces)
        {
            foreach (Vector2I cell in Enumerable.Range(0, piece.Size.X * piece.Size.Y).Select(index => piece.Cell + new Vector2I(index % piece.Size.X, index / piece.Size.X)))
            {
                if (!area.HasPoint(cell) || (!piece.Kind.Flat && (!nook.Floor.Free(cell) || nook.Kept.Contains(cell) || !solid.Add(cell))))
                {
                    return false;
                }
            }
        }

        foreach (Spot spot in spots)
        {
            Vector2I cell = Cell(spot);
            if (!area.HasPoint(cell) || (!solid.Contains(cell) && !nook.Floor.Free(cell)) || nook.Floor.Spots.Any(other => other.Position.DistanceTo(spot.Position) < 0.3f))
            {
                return false;
            }
        }

        nook.Floor.Furnishings.AddRange(pieces);
        if (solid.Count > 0 && !Walkable(nook, spots))
        {
            nook.Floor.Furnishings.RemoveRange(nook.Floor.Furnishings.Count - pieces.Count, pieces.Count);
            return false;
        }

        nook.Floor.Spots.AddRange(spots);
        nook.Kept.UnionWith(spots.Select(Cell).Where(nook.Floor.Free));
        return true;
    }

    private bool Walkable(Nook nook, IReadOnlyList<Spot> added)
    {
        Rect2I area = nook.Room.Area;
        List<Vector2I> free = [.. Enumerable.Range(0, area.Size.X * area.Size.Y).Select(index => area.Position + new Vector2I(index % area.Size.X, index / area.Size.X)).Where(nook.Floor.Free)];
        if (free.Count == 0)
        {
            return false;
        }

        HashSet<Vector2I> reached = [free[0]];
        Queue<Vector2I> open = new([free[0]]);
        while (open.TryDequeue(out Vector2I from))
        {
            foreach (Vector2I next in beside.Select(step => from + step))
            {
                if (area.HasPoint(next) && nook.Floor.Free(next) && reached.Add(next))
                {
                    open.Enqueue(next);
                }
            }
        }

        // A seat or a bed is walked to from beside it.
        return reached.Count == free.Count && nook.Floor.Spots.Concat(added)
            .Select(Cell)
            .Where(cell => area.HasPoint(cell) && !nook.Floor.Free(cell))
            .All(cell => beside.Any(step => reached.Contains(cell + step)));
    }

    private Vector2I Cell(Spot spot)
        => new((int)spot.Position.X, (int)spot.Position.Y);

    private bool Put(Nook nook, FurnitureKind kind, int x, int y, bool turned = false)
        => Place(nook, [Piece(nook, kind, x, y, turned)], []);

    private bool Stand(Nook nook, float x, float y, Facing facing, Pose pose = Pose.None)
        => Place(nook, [], [At(nook, SpotUse.Stand, x, y, facing, pose)]);

    private bool Exercise(Nook nook, float x, float y, Facing facing, Pose pose)
        => Place(nook, [], [At(nook, SpotUse.Exercise, x, y, facing, pose)]);

    private bool Work(Nook nook, float x, float y, Facing facing, Pose pose = Pose.Work)
        => Place(nook, [], [At(nook, SpotUse.Work, x, y, facing, pose)]);

    private bool Browse(Nook nook, float x, float y, Facing facing, Pose pose = Pose.None)
        => Place(nook, [], [At(nook, SpotUse.Browse, x, y, facing, pose)]);

    private bool Bed(Nook nook, int x, int y)
        => Place(nook, [Piece(nook, FurnitureKind.Bed, x, y)], [At(nook, SpotUse.Bed, x + 0.5f, y + 1.1f, Facing.SouthWest, raise: 8)]);

    private void SickBed(Nook nook, int x)
        => Place(nook, [Piece(nook, FurnitureKind.HospitalBed, x, 0)], [At(nook, SpotUse.Bed, x + 0.5f, 1.1f, Facing.SouthWest, raise: 8)]);

    private bool Stove(Nook nook, int x, int y)
        => Place(nook, [Piece(nook, FurnitureKind.Stove, x, y)], [At(nook, SpotUse.Work, x + 0.5f, y + 1.5f, Facing.NorthEast, Pose.Work)]);

    private bool Armchair(Nook nook, int x, int y)
        => Place(nook, [Piece(nook, FurnitureKind.Armchair, x, y)], [At(nook, SpotUse.Seat, x + 0.5f, y + 0.65f, Facing.SouthWest, raise: 6)]);

    private bool Sofa(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.Sofa, x, y)],
            [At(nook, SpotUse.Seat, x + 0.65f, y + 0.65f, Facing.SouthWest, raise: 6), At(nook, SpotUse.Seat, x + 1.35f, y + 0.65f, Facing.SouthWest, raise: 6)]);

    // A booth bench against the left wall with its table before it.
    private bool SideBooth(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.Booth, x, y, true), Piece(nook, FurnitureKind.Table, x + 1, y)],
            [At(nook, SpotUse.Seat, x + 0.6f, y + 0.6f, Facing.SouthEast, raise: 6), At(nook, SpotUse.Seat, x + 0.6f, y + 1.4f, Facing.SouthEast, raise: 6)]);

    private bool Chair(Nook nook, int x, int y, bool atTable)
        => Place(nook, [Piece(nook, FurnitureKind.Chair, x, y)], [At(nook, SpotUse.Seat, x + 0.5f, y + 0.55f, Facing.SouthWest, atTable: atTable, raise: 5)]);

    private bool Table(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.Table, x, y), Piece(nook, FurnitureKind.Chair, x, y - 1), Piece(nook, FurnitureKind.Chair, x - 1, y, true)],
            [At(nook, SpotUse.Seat, x + 0.5f, y - 0.45f, Facing.SouthWest, atTable: true, raise: 5), At(nook, SpotUse.Seat, x - 0.45f, y + 0.5f, Facing.SouthEast, atTable: true, raise: 5)]);

    private bool LongTable(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.LongTable, x, y), Piece(nook, FurnitureKind.Chair, x, y - 1), Piece(nook, FurnitureKind.Chair, x + 1, y - 1)],
            [At(nook, SpotUse.Seat, x + 0.5f, y - 0.45f, Facing.SouthWest, atTable: true, raise: 5), At(nook, SpotUse.Seat, x + 1.5f, y - 0.45f, Facing.SouthWest, atTable: true, raise: 5)]);

    private bool Pew(Nook nook, int x, int y)
        => Place(nook, [Piece(nook, FurnitureKind.Pew, x, y)], [.. Enumerable.Range(0, 3).Select(place => At(nook, SpotUse.Seat, x + place + 0.5f, y + 0.5f, Facing.NorthEast, raise: 5))]);

    // A desk's user sits at its open side, facing the screen.
    private bool Desk(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.Desk, x, y), Piece(nook, FurnitureKind.DeskStool, x + 1, y + 1)],
            [At(nook, SpotUse.Work, x + 1.5f, y + 1.25f, Facing.NorthEast, Pose.Type, sits: true, raise: 5)]);

    // Counters run along X, served from behind and queued at in front.
    private bool Counter(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.Counter, x, y)],
            [At(nook, SpotUse.Work, x + 1f, y - 0.4f, Facing.SouthWest, Pose.Work), At(nook, SpotUse.Browse, x + 1f, y + 1.5f, Facing.NorthEast, Pose.Offer)]);

    // A counter with stools drawn up to it.
    private void Serve(Nook nook, int x, int y)
    {
        if (!Place(nook, [Piece(nook, FurnitureKind.Counter, x, y)], [At(nook, SpotUse.Work, x + 1f, y - 0.4f, Facing.SouthWest, Pose.Work)]))
        {
            return;
        }

        foreach (int column in Enumerable.Range(x, 2))
        {
            Place(nook, [Piece(nook, FurnitureKind.Stool, column, y + 1)], [At(nook, SpotUse.Seat, column + 0.5f, y + 1.55f, Facing.NorthEast, raise: 8)]);
        }
    }

    private bool Register(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.Register, x, y)],
            [At(nook, SpotUse.Work, x + 0.5f, y - 0.4f, Facing.SouthWest, Pose.Work), At(nook, SpotUse.Browse, x + 0.5f, y + 1.5f, Facing.NorthEast, Pose.Offer)]);

    private bool Aisle(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.Goods, x, y)],
            [At(nook, SpotUse.Browse, x + 0.5f, y + 1.5f, Facing.NorthEast), At(nook, SpotUse.Browse, x + 1.5f, y + 1.5f, Facing.NorthEast)]);
}
