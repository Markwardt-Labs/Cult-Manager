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
                Hall(nook);
                break;
            case RoomUse.Corridor:
                Passage(nook);
                break;
            case RoomUse.Unit:
                Guestroom(nook);
                break;
            case RoomUse.Shrine:
                Shrine(nook);
                break;
            case RoomUse.Sanctum:
                Sanctum(nook);
                break;
            case RoomUse.Dorm:
                Dormitory(nook);
                break;
            case RoomUse.Ritual:
                Rites(nook);
                break;
            case RoomUse.Living:
                Living(nook);
                break;
            case RoomUse.Kitchen:
                Kitchen(nook);
                break;
            case RoomUse.Bedroom:
                Bedroom(nook);
                break;
            case RoomUse.Washroom:
                Bathroom(nook);
                break;
            case RoomUse.Restroom:
                Restroom(nook);
                break;
            case RoomUse.Utility:
                Utility(nook);
                break;
            case RoomUse.DiningRoom:
                DiningRoom(nook);
                break;
            case RoomUse.Study:
                Study(nook);
                break;
            case RoomUse.Lounge:
                Lounge(nook);
                break;
            case RoomUse.Dining:
                Diner(nook);
                break;
            case RoomUse.Barroom:
                Barroom(nook);
                break;
            case RoomUse.Servery:
                Row(nook, 0, FurnitureKind.BottleShelf, FurnitureKind.Cooler, FurnitureKind.BottleShelf);
                foreach (int x in Every(1, width - 2, 2))
                {
                    Serve(nook, x, 2);
                }

                Side(nook, 0, 3, 1, FurnitureKind.Barrel);
                break;
            case RoomUse.Dance:
                Dancehall(nook);
                break;
            case RoomUse.Shop:
                Shop(nook);
                break;
            case RoomUse.Market:
                Market(nook);
                break;
            case RoomUse.Grocery:
                foreach (int y in Every(2, depth - 3, 3))
                {
                    foreach (int x in Every(1, width - 2, 3))
                    {
                        Place(nook, [Piece(nook, FurnitureKind.Produce, x, y)], [At(nook, SpotUse.Browse, x + 1f, y + 1.5f, Facing.NorthEast)]);
                    }
                }

                Row(nook, 0, FurnitureKind.Cooler);
                Side(nook, 0, 2, 0, FurnitureKind.Cooler);
                Row(nook, depth - 1, 3, 2, FurnitureKind.Produce, FurnitureKind.ShoppingCart, FurnitureKind.Barrel);
                break;
            case RoomUse.Laundry:
                Launderette(nook);
                break;
            case RoomUse.Store:
                Storeroom(nook);
                break;
            case RoomUse.Racks:
                Racks(nook);
                break;
            case RoomUse.Loading:
                Loading(nook);
                break;
            case RoomUse.Office:
                Office(nook);
                break;
            case RoomUse.Workshop:
                Workshop(nook);
                break;
            case RoomUse.Garage:
                Garage(nook);
                break;
            case RoomUse.Counters:
                Counters(nook);
                break;
            case RoomUse.Vault:
                Put(nook, FurnitureKind.Vault, (width / 2) - 1, 0);
                Row(nook, 0, FurnitureKind.Safe, FurnitureKind.Cabinet);
                foreach (int y in Every(3, depth - 2, 2))
                {
                    foreach (int x in Every(1, width - 1, 3))
                    {
                        Put(nook, FurnitureKind.Safe, x, y);
                        Put(nook, FurnitureKind.Safe, x + 1, y);
                    }
                }

                Work(nook, 1.5f, 1.5f, Facing.NorthEast, Pose.Search);
                Work(nook, width - 1.5f, 1.5f, Facing.NorthEast, Pose.Search);
                break;
            case RoomUse.Chief:
                Chief(nook);
                break;
            case RoomUse.Council:
                Council(nook);
                break;
            case RoomUse.Cells:
                Lockup(nook);
                break;
            case RoomUse.Lockers:
                foreach (int y in Every(0, depth - 2, 3))
                {
                    foreach (int x in Every(1, width - 2, 2))
                    {
                        if (Put(nook, FurnitureKind.Lockers, x, y))
                        {
                            Work(nook, x + 1f, y + 1.5f, Facing.NorthEast);
                        }
                    }

                    if (y > 0)
                    {
                        Bench(nook, (width / 2) - 1, y - 1);
                    }
                }

                _ = Sofa(nook, width - 3, depth - 1) || Sofa(nook, 0, depth - 2);
                Side(nook, 0, 1, 2, FurnitureKind.Basket, FurnitureKind.CoatRack);
                Side(nook, width - 1, 1, 2, FurnitureKind.TrashBin, FurnitureKind.WaterCooler);
                Stand(nook, width - 1.5f, depth - 1.5f, Facing.NorthWest);
                break;
            case RoomUse.Bay:
                Bay(nook);
                break;
            case RoomUse.Bunks:
                foreach (int y in Every(0, depth - 2, 3))
                {
                    foreach (int x in Every(0, width - 1, 3))
                    {
                        Bed(nook, x, y);
                        Put(nook, FurnitureKind.Nightstand, x + 1, y);
                    }
                }

                Side(nook, width - 1, 1, 1, FurnitureKind.Cabinet);
                Row(nook, depth - 1, 2, 1, FurnitureKind.Luggage, FurnitureKind.CoatRack, FurnitureKind.Basket);
                Stand(nook, width - 1.5f, depth - 1.5f, Facing.NorthWest);
                break;
            case RoomUse.Mess:
                Mess(nook);
                break;
            case RoomUse.Sanctuary:
                Sanctuary(nook);
                break;
            case RoomUse.Camp:
                Camp(nook);
                break;
            case RoomUse.Screen:
                Auditorium(nook);
                break;
            case RoomUse.Foyer:
                Foyer(nook);
                break;
            case RoomUse.Weights:
                foreach (int y in Every(2, depth - 2, 4))
                {
                    foreach (int x in Every(1, width - 2, 3))
                    {
                        if (Put(nook, FurnitureKind.WeightBench, x, y))
                        {
                            Exercise(nook, x + 0.5f, y + 1.5f, Facing.NorthEast, Pose.Hammer);
                            Exercise(nook, x + 1.5f, y + 1.5f, Facing.NorthEast, Pose.Cheer);
                        }
                    }
                }

                Row(nook, 0, FurnitureKind.Dumbbells);
                Side(nook, 0, 2, 1, FurnitureKind.Barrel, FurnitureKind.WaterCooler, FurnitureKind.TrashBin);
                Work(nook, width - 0.5f, 1.5f, Facing.SouthWest, Pose.Talk);
                break;
            case RoomUse.Cardio:
                foreach (int y in Every(1, depth - 2, 4))
                {
                    foreach (int x in Every(1, width - 1, 2))
                    {
                        Place(nook, [Piece(nook, FurnitureKind.Treadmill, x, y)], [At(nook, SpotUse.Exercise, x + 0.5f, y + 1.3f, Facing.NorthEast, Pose.Dance, raise: 3)]);
                    }
                }

                foreach (int x in Every(1, width - 1, 3))
                {
                    if (Put(nook, FurnitureKind.PunchingBag, x, depth - 2))
                    {
                        Exercise(nook, x + 1.5f, depth - 1.5f, Facing.NorthWest, Pose.Hammer);
                    }
                }

                Row(nook, 0, 0, 2, FurnitureKind.Television, FurnitureKind.WaterCooler, FurnitureKind.Palm);
                break;
            case RoomUse.Classroom:
                Classroom(nook);
                break;
            case RoomUse.Stacks:
                Stacks(nook);
                break;
            case RoomUse.Reading:
                Reading(nook);
                break;
            case RoomUse.Exam:
                Surgery(nook);
                break;
            case RoomUse.Ward:
                Ward(nook);
                break;
            case RoomUse.Waiting:
                Waiting(nook);
                break;
            case RoomUse.Studio:
                Studio(nook);
                break;
            case RoomUse.Press:
                foreach (int y in Every(1, depth - 2, 4))
                {
                    foreach (int x in Every(1, width - 2, 4))
                    {
                        if (Put(nook, FurnitureKind.Press, x, y))
                        {
                            Work(nook, x + 2.5f, y + 0.5f, Facing.NorthWest);
                            Work(nook, x + 1f, y + 2.5f, Facing.NorthEast);
                        }
                    }
                }

                Row(nook, 0, 0, 1, FurnitureKind.Cabinet, FurnitureKind.Workbench, FurnitureKind.Copier);
                Side(nook, 0, 2, 1, FurnitureKind.Boxes, FurnitureKind.Barrel);
                Side(nook, width - 1, 1, 1, FurnitureKind.Boxes, FurnitureKind.TrashBin);
                break;
            case RoomUse.Sorting:
                foreach (int y in Every(0, depth - 2, 3))
                {
                    foreach (int x in Every(1, width - 2, 3))
                    {
                        if (Put(nook, FurnitureKind.Sorter, x, y))
                        {
                            Work(nook, x + 1f, y + 1.5f, Facing.NorthEast, Pose.Browse);
                        }
                    }
                }

                Row(nook, depth - 1, 1, 2, FurnitureKind.LongTable, FurnitureKind.Boxes, FurnitureKind.ShoppingCart);
                Side(nook, 0, 1, 1, FurnitureKind.Boxes);
                Side(nook, width - 1, 1, 1, FurnitureKind.Boxes, FurnitureKind.Luggage, FurnitureKind.TrashBin);
                break;
            case RoomUse.Machines:
                Factory(nook);
                break;
            default:
                break;
        }
    }

    // An entrance hall or landing: seats along the walls, a runner of rugs down the middle.
    private void Hall(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        bool dwelling = nook.Site is SiteKind.Apartments or SiteKind.Motel;
        Put(nook, FurnitureKind.Palm, 0, 0);
        Row(nook, 0, 1, 1, dwelling
            ? [FurnitureKind.Mailboxes, FurnitureKind.Bench, FurnitureKind.VendingMachine, FurnitureKind.Plant]
            : [FurnitureKind.Bench, FurnitureKind.GrandfatherClock, FurnitureKind.Sofa, FurnitureKind.Plant]);
        // Seats gathered about low tables wherever the floor is wide enough.
        if (width >= 6)
        {
            Gathering(nook, 1, 2, width - 2, depth - 2, 4, 3);
        }

        Side(nook, 0, 2, 3, nook.Site switch
        {
            SiteKind.Motel => [FurnitureKind.VendingMachine, FurnitureKind.WaterCooler, FurnitureKind.Luggage, FurnitureKind.Plant],
            SiteKind.Mansion => [FurnitureKind.Statue, FurnitureKind.Palm, FurnitureKind.CoatRack],
            _ => [FurnitureKind.Plant, FurnitureKind.CoatRack, FurnitureKind.TrashBin],
        });
        Side(nook, width - 1, 2, 3, nook.Site == SiteKind.Mansion ? [FurnitureKind.Statue, FurnitureKind.Palm] : [FurnitureKind.Plant, FurnitureKind.FloorLamp]);
        Stand(nook, 1.5f, depth - 1.5f, Facing.SouthEast);
        Stand(nook, width - 1.5f, depth - 1.5f, Facing.NorthWest);
        Stand(nook, (width / 2) + 0.5f, (depth / 2) + 0.5f, Facing.SouthWest);
        Stand(nook, (width / 2) - 0.5f, 1.5f, Facing.SouthWest);
    }

    private void Passage(Nook nook)
    {
        int width = nook.Width;
        int middle = nook.Depth / 2;
        foreach (int x in Every(1, width - 1, 1))
        {
            Put(nook, FurnitureKind.Runner, x, middle);
        }

        Row(nook, 0, 0, 4, FurnitureKind.Plant, FurnitureKind.Bench, FurnitureKind.TrashBin, FurnitureKind.FloorLamp);
        if (nook.Depth >= 4)
        {
            Row(nook, nook.Depth - 1, 5, 6, FurnitureKind.Plant, FurnitureKind.Bench);
        }

        foreach (int x in Every(2, width - 1, 3))
        {
            Stand(nook, x + 0.5f, middle + 0.5f, x % 2 == 0 ? Facing.SouthWest : Facing.NorthEast);
        }
    }

    private void Utility(Nook nook)
    {
        int width = nook.Width;
        Row(nook, 0, Pick(nook, 1, 3) switch
        {
            1 => [FurnitureKind.Sink, FurnitureKind.Washer, FurnitureKind.Cabinet, FurnitureKind.Washer],
            2 => [FurnitureKind.Cabinet, FurnitureKind.Washer, FurnitureKind.Washer, FurnitureKind.Sink],
            _ => [FurnitureKind.Washer, FurnitureKind.Washer, FurnitureKind.Sink, FurnitureKind.Cabinet],
        });
        Side(nook, 0, 2, 1, One(nook, 2, FurnitureKind.Basket, FurnitureKind.Barrel), FurnitureKind.Boxes);
        Side(nook, width - 1, 2, 1, nook.Room.Decor == 0 ? FurnitureKind.Cabinet : One(nook, 3, FurnitureKind.Boxes, FurnitureKind.TrashBin), FurnitureKind.Basket);
        Stand(nook, (width / 2) + 0.5f, 2.5f, Facing.NorthEast);
    }

    // A tent's one room. Its number is spent in turn on the end the bed lies at and where everything else is put down.
    private void Camp(Nook nook)
    {
        int number = Math.Max(0, nook.Room.Decor - 1);
        bool right = number % 2 == 1;
        int near = right ? nook.Width - 1 : 0;
        int far = nook.Width - 1 - near;
        FurnitureKind[] things = [FurnitureKind.Boxes, FurnitureKind.Luggage, FurnitureKind.Barrel, FurnitureKind.Nightstand];
        Vector2I[] places = [new(far, 0), new(right ? near - 1 : near + 1, 0), new(far, 2), new(near, 2)];
        Bed(nook, near, 0);
        foreach ((Vector2I place, int index) in places.Select((place, index) => (place, index)))
        {
            Put(nook, things[(index + (number / 2)) % things.Length], place.X, place.Y);
        }

        Put(nook, One(nook, 1, FurnitureKind.Runner, FurnitureKind.Rug, FurnitureKind.BlueRug), 1, 2);
        Put(nook, One(nook, 2, FurnitureKind.Basket, FurnitureKind.Candles, FurnitureKind.Plant), nook.Width - 1, nook.Depth - 1);
        Stand(nook, nook.Width - 1.5f, nook.Depth - 0.5f, Facing.NorthWest);
    }

    private void Guestroom(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        int favored = Pick(nook, 1, 3) switch
        {
            1 => width - 2,
            2 => 2,
            _ => 1,
        };
        int? bed = new[] { favored }.Concat(Enumerable.Range(0, width)).Where(x => Bed(nook, x, 0)).Select(x => (int?)x).FirstOrDefault();
        if (bed is int at)
        {
            Put(nook, FurnitureKind.Nightstand, at - 1, 0);
            Put(nook, FurnitureKind.Nightstand, at + 1, 0);
        }

        _ = Pick(nook, 2, 2) == 0
            ? Right(width, x => Put(nook, FurnitureKind.Wardrobe, x - 1, 0))
            : Left(width, x => Put(nook, FurnitureKind.Wardrobe, x, 0));
        Put(nook, One(nook, 3, FurnitureKind.Rug, FurnitureKind.BlueRug, FurnitureKind.Runner), 2, 2);
        Side(nook, 0, 2, 1, Pick(nook, 4, 3) switch
        {
            1 => [FurnitureKind.Television, FurnitureKind.Plant, FurnitureKind.Dresser],
            2 => [FurnitureKind.Bookshelf, FurnitureKind.Television, FurnitureKind.FloorLamp],
            _ => [FurnitureKind.Dresser, FurnitureKind.Television],
        });
        switch (Pick(nook, 5, 3))
        {
            case 1:
                _ = Sofa(nook, width - 3, 4) || Sofa(nook, 2, 4);
                Put(nook, FurnitureKind.CoffeeTable, width - 3, 3);
                break;
            case 2:
                _ = Table(nook, width - 2, 3) || Table(nook, width - 2, 4);
                _ = Armchair(nook, width - 1, 5);
                break;
            default:
                _ = Armchair(nook, width - 1, 2) || Armchair(nook, width - 2, 2);
                Put(nook, FurnitureKind.CoffeeTable, width - 2, 3);
                _ = Armchair(nook, width - 1, 4);
                break;
        }

        Put(nook, One(nook, 6, FurnitureKind.FloorLamp, FurnitureKind.Plant, FurnitureKind.Candles), width - 1, 1);
        _ = depth >= 8 && Table(nook, 2, depth - 2);
        Put(nook, One(nook, 7, FurnitureKind.Luggage, FurnitureKind.Boxes, FurnitureKind.Basket, FurnitureKind.CoatRack), 0, depth - 1);
        Put(nook, One(nook, 8, FurnitureKind.Plant, FurnitureKind.Palm, FurnitureKind.Globe, FurnitureKind.TrashBin), width - 1, depth - 1);
        Stand(nook, width - 1.5f, depth - 0.5f, Facing.NorthWest);
    }

    private void Shrine(Nook nook)
    {
        int width = nook.Width;
        Left(width, x => Bed(nook, x, 0));
        Left(width, x => Put(nook, FurnitureKind.Candles, x, 0));
        _ = width >= 4 && Left(width, x => Put(nook, FurnitureKind.Altar, x, 0));
        Left(width, x => Put(nook, FurnitureKind.Candles, x, 0));
        Right(width, x => Put(nook, FurnitureKind.Bookshelf, x - 1, 0));
        Put(nook, FurnitureKind.Candles, 0, nook.Depth - 1);
        Armchair(nook, width - 1, 2);
        Ring(nook, nook.Room.Area.Size / 2, (Math.Min(width, nook.Depth) / 2f) - 0.5f, 6);
        Stand(nook, width - 1.5f, nook.Depth - 0.5f, Facing.NorthWest);
    }

    private void Dormitory(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(0, depth - 2, 3))
        {
            foreach (int x in Every(0, width, 3))
            {
                Bed(nook, x, y);
                Put(nook, x % 2 == 0 ? FurnitureKind.Nightstand : FurnitureKind.Candles, x + 1, y);
            }
        }

        Side(nook, width - 1, 2, 2, FurnitureKind.Cabinet, FurnitureKind.Luggage);
        Row(nook, depth - 1, 1, 2, FurnitureKind.Luggage, FurnitureKind.Basket, FurnitureKind.Bookshelf, FurnitureKind.CoatRack);
        Stand(nook, width - 1.5f, depth - 0.5f, Facing.NorthWest);
    }

    private void Rites(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Put(nook, FurnitureKind.Altar, (width / 2) - 1, 0);
        Row(nook, 0, 0, 1, FurnitureKind.Candles, FurnitureKind.Statue);
        if (width >= 6 && depth >= 6)
        {
            Circle(nook, new((width - 4) / 2, (depth - 4) / 2));
        }
        else
        {
            Ring(nook, new Vector2(width / 2f, depth / 2f), (Math.Min(width, depth) / 2f) - 0.5f, 6);
        }

        Side(nook, 0, 2, 2, FurnitureKind.Candles);
        Side(nook, width - 1, 2, 2, FurnitureKind.Candles);
        Row(nook, depth - 1, 1, 2, FurnitureKind.Candles, FurnitureKind.Bench);
    }

    private void Sanctum(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        int ring = Math.Max(2, Math.Min(4, (depth - 4) / 2));
        Left(width, x => Bed(nook, x, 0));
        Left(width, x => Put(nook, FurnitureKind.Bookshelf, x, 0));
        Put(nook, FurnitureKind.Altar, (width / 2) - 1, 1);
        Put(nook, FurnitureKind.Candles, (width / 2) - 2, 1);
        Put(nook, FurnitureKind.Candles, (width / 2) + 1, 1);
        Right(width, x => Put(nook, FurnitureKind.Bookshelf, x - 1, 0));
        Right(width, x => Put(nook, FurnitureKind.Statue, x, 0));
        Left(width, x => Armchair(nook, x, 0));
        Circle(nook, new((width - 4) / 2, ring));
        // A long hall has pews behind the circle, an aisle between them.
        foreach (int y in Every(ring + 5, depth - 3, 2))
        {
            Pew(nook, (width / 2) - 4, y);
            Pew(nook, (width / 2) + 1, y);
        }

        foreach (int y in Every(ring + 4, depth - 1, 1))
        {
            Put(nook, FurnitureKind.Runner, (width / 2) - 1, y);
            Put(nook, FurnitureKind.Runner, width / 2, y);
        }

        Side(nook, 0, 2, 2, FurnitureKind.Candles, FurnitureKind.Statue);
        Side(nook, width - 1, 2, 2, FurnitureKind.Candles, FurnitureKind.Palm);
        _ = Sofa(nook, width - 3, depth - 1) || Sofa(nook, width - 3, depth - 2);
        Table(nook, 2, depth - 1);
        Stand(nook, (width / 2) + 0.5f, 2.5f, Facing.SouthWest);
    }

    private void Living(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        int sofa = Pick(nook, 1, 3) switch
        {
            1 => 2,
            2 => Math.Max(1, width - 4),
            _ => 1,
        };
        FurnitureKind[] features =
        [
            FurnitureKind.Fireplace, FurnitureKind.Bookshelf, FurnitureKind.Aquarium, FurnitureKind.Piano, FurnitureKind.Dresser,
            FurnitureKind.GrandfatherClock,
        ];
        int first = Pick(nook, 2, features.Length);
        int second = (first + 1 + Pick(nook, 3, features.Length - 1)) % features.Length;
        _ = Sofa(nook, sofa, 0) || Left(width, x => Sofa(nook, x, 0));
        Put(nook, One(nook, 4, FurnitureKind.FloorLamp, FurnitureKind.Plant, FurnitureKind.Candles, FurnitureKind.Palm), sofa - 1, 0);
        if (width >= 7)
        {
            Right(width, x => Feature(nook, features[first], x));
        }

        Right(width, x => Feature(nook, features[second], x));
        Put(nook, One(nook, 5, FurnitureKind.Rug, FurnitureKind.BlueRug, FurnitureKind.Runner), sofa, 1);
        Put(nook, FurnitureKind.CoffeeTable, sofa, 2);
        _ = Armchair(nook, Pick(nook, 6, 2) == 0 ? sofa + 2 : sofa - 1, 1) || Armchair(nook, sofa + 2, 1);
        Put(nook, FurnitureKind.Television, 0, Pick(nook, 7, 2) == 0 ? depth - 2 : 2, true);
        _ = Pick(nook, 8, 3) switch
        {
            1 => Table(nook, 2, depth - 1) || Table(nook, width - 1, depth - 1),
            2 => LongTable(nook, width - 3, depth - 1) || Table(nook, width - 1, depth - 1),
            _ => Table(nook, width - 1, depth - 1) || Table(nook, 2, depth - 1),
        };
        if (width >= 8)
        {
            _ = (Pick(nook, 9, 2) == 0 && Piano(nook, width - 4, 0)) || Put(nook, FurnitureKind.Aquarium, width - 4, 0);
            Put(nook, One(nook, 10, FurnitureKind.BlueRug, FurnitureKind.Rug), width - 4, depth - 3);
        }

        Right(width, x => Put(nook, One(nook, 11, FurnitureKind.Plant, FurnitureKind.Palm, FurnitureKind.Globe, FurnitureKind.CoatRack, FurnitureKind.FloorLamp), x, 1));
        if (width >= 9)
        {
            Sofa(nook, 3, depth - 3);
            Put(nook, FurnitureKind.CoffeeTable, 3, depth - 2);
            Armchair(nook, 5, depth - 3);
        }

        Side(nook, 0, 1, 2, Pick(nook, 12, 4) switch
        {
            1 => [FurnitureKind.Bookshelf, FurnitureKind.Palm],
            2 => [FurnitureKind.Plant, FurnitureKind.Bookshelf],
            3 => [FurnitureKind.Basket, FurnitureKind.Dresser],
            _ => [FurnitureKind.Dresser, FurnitureKind.Plant],
        });
        if (nook.Site is SiteKind.House1 or SiteKind.House2 or SiteKind.House3 or SiteKind.House4)
        {
            Put(nook, One(nook, 13, FurnitureKind.Toys, FurnitureKind.Basket, FurnitureKind.Globe), 3, depth - 2);
            Put(nook, FurnitureKind.CoatRack, 0, depth - 1);
        }

        Stand(nook, (width / 2) + 0.5f, (depth / 2) + 0.5f, Facing.SouthWest);
        Stand(nook, 1.5f, depth - 0.5f, Facing.SouthEast);
    }

    private void Kitchen(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        bool worked = nook.Site is SiteKind.Diner or SiteKind.Cafe or SiteKind.BurgerBar;
        // Which end the fridge and the stove take.
        switch (Pick(nook, 1, 3))
        {
            case 1:
                Right(width, x => Put(nook, FurnitureKind.Fridge, x, 0));
                _ = Stove(nook, 1, 0) || Left(width, x => Stove(nook, x, 0));
                Row(nook, 0, FurnitureKind.Sink, FurnitureKind.KitchenCounter);
                break;
            case 2:
                Right(width, x => Stove(nook, x - 1, 0));
                Right(width, x => Put(nook, FurnitureKind.Fridge, x, 0));
                Row(nook, 0, FurnitureKind.KitchenCounter, FurnitureKind.Sink);
                break;
            default:
                Put(nook, FurnitureKind.Fridge, 0, 0);
                foreach (int x in worked ? Every(1, width, 2) : [1])
                {
                    Stove(nook, x, 0);
                }

                Row(nook, 0, 1, 0, FurnitureKind.KitchenCounter, FurnitureKind.Sink);
                break;
        }

        if (nook.Room.Decor == 0)
        {
            Side(nook, width - 1, 1, 1, FurnitureKind.Fridge, FurnitureKind.Barrel, FurnitureKind.Basket);
        }
        else
        {
            Side(nook, width - 1, 2, 2, One(nook, 2, FurnitureKind.Basket, FurnitureKind.Barrel, FurnitureKind.Plant), FurnitureKind.TrashBin);
        }

        if (worked)
        {
            foreach (int x in Every(1, width - 2, 3))
            {
                if (Put(nook, FurnitureKind.KitchenCounter, x, 2))
                {
                    Work(nook, x + 1f, 3.5f, Facing.NorthEast);
                }
            }

            Side(nook, 0, 1, 1, FurnitureKind.Cooler, FurnitureKind.TrashBin);
        }
        else
        {
            _ = Pick(nook, 3, 3) switch
            {
                1 => Table(nook, 2, depth - 1) || Table(nook, 1, depth - 2),
                2 => LongTable(nook, 1, depth - 2) || Table(nook, 2, depth - 1) || Table(nook, 1, depth - 2),
                _ => Table(nook, width - 2, depth - 1) || Table(nook, 2, depth - 1) || Table(nook, 1, depth - 2),
            };
            Side(nook, 0, 2, 2, Pick(nook, 4, 3) switch
            {
                1 => [FurnitureKind.KitchenCounter, FurnitureKind.Cabinet],
                2 => [FurnitureKind.Cabinet, FurnitureKind.Plant],
                _ => [FurnitureKind.Cabinet, FurnitureKind.TrashBin],
            });
        }
    }

    private void Bedroom(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        bool right = Pick(nook, 1, 2) == 1;
        int beds = 0;
        if (nook.Room.Doubles > 0)
        {
            // Toward whichever end it favors, and anywhere it will go before not at all.
            int[] favored = right ? [width - 3, 1] : [1, width - 3];
            int? at = favored.Concat(Enumerable.Range(0, width)).Where(x => DoubleBed(nook, x, 0)).Select(x => (int?)x).FirstOrDefault();
            if (at is int bed)
            {
                Put(nook, FurnitureKind.Nightstand, bed - 1, 0);
                Put(nook, FurnitureKind.Nightstand, bed + 2, 0);
            }
            else
            {
                _ = Enumerable.Range(width, width * (depth - 1)).Any(index => DoubleBed(nook, index % width, index / width));
            }
        }

        // A room with no double bed has at least one single, whether or not anybody is to live in it.
        int singles = nook.Room.Doubles > 0 ? nook.Room.Beds : Math.Max(1, nook.Room.Beds);
        foreach (int x in Enumerable.Range(0, width / 3).Select(place => right ? width - 2 - (place * 3) : (place * 3) + 1))
        {
            if (beds < singles && Bed(nook, x, 0))
            {
                beds++;
                Put(nook, FurnitureKind.Nightstand, right ? x + 1 : x - 1, 0);
            }
        }

        foreach (int index in Enumerable.Range(0, width * depth).Where(_ => beds < nook.Room.Beds))
        {
            beds += beds < nook.Room.Beds && Bed(nook, index % width, index / width) ? 1 : 0;
        }

        switch (Pick(nook, 2, 3))
        {
            case 1:
                Right(width, x => Put(nook, FurnitureKind.Wardrobe, x - 1, 0));
                Side(nook, 0, 2, 2, FurnitureKind.Dresser, FurnitureKind.Plant);
                break;
            case 2:
                Side(nook, 0, 2, 1, FurnitureKind.Dresser, FurnitureKind.Wardrobe, FurnitureKind.Basket);
                break;
            default:
                if (nook.Room.Decor == 0)
                {
                    Side(nook, 0, 2, 0, FurnitureKind.Wardrobe);
                }
                else
                {
                    Put(nook, FurnitureKind.Wardrobe, 0, 2, true);
                    Put(nook, FurnitureKind.Wardrobe, 0, 4, true);
                    Side(nook, 0, 6, 2, FurnitureKind.Basket, FurnitureKind.Plant);
                }

                break;
        }

        if (nook.Room.Decor == 0)
        {
            Side(nook, width - 1, 1, 0, FurnitureKind.Dresser, FurnitureKind.FloorLamp);
        }
        else
        {
            Side(nook, width - 1, 2, 2, One(nook, 3, FurnitureKind.Plant, FurnitureKind.FloorLamp, FurnitureKind.CoatRack), One(nook, 4, FurnitureKind.FloorLamp, FurnitureKind.Candles, FurnitureKind.Basket));
        }

        // A room this size is somebody's sitting room too.
        if (width >= 8 && depth >= 7)
        {
            Row(nook, 0, 5, 1, One(nook, 5, FurnitureKind.Bookshelf, FurnitureKind.Fireplace), One(nook, 6, FurnitureKind.Fireplace, FurnitureKind.Aquarium), FurnitureKind.Plant);
            if (Sofa(nook, width - 5, depth - 4))
            {
                Put(nook, FurnitureKind.Rug, width - 5, depth - 3);
                Put(nook, FurnitureKind.CoffeeTable, width - 5, depth - 3);
                _ = Armchair(nook, width - 3, depth - 3);
            }
        }

        // A long, narrow one has its far end to sit in.
        if (width < 8 && depth >= 9)
        {
            _ = Armchair(nook, 1, depth - 5) || Armchair(nook, 2, depth - 5);
            Put(nook, FurnitureKind.CoffeeTable, 2, depth - 4);
            Put(nook, FurnitureKind.Bookshelf, width - 2, depth - 2);
        }

        switch (Pick(nook, 7, 3))
        {
            case 1:
                _ = Desk(nook, width - 3, depth - 3) || Desk(nook, 1, depth - 3);
                break;
            case 2:
                _ = Armchair(nook, width - 2, depth - 2);
                break;
            default:
                break;
        }

        FurnitureKind usual = nook.Room.Area.Position.X % 2 == 0 ? FurnitureKind.Rug : FurnitureKind.BlueRug;
        Put(nook, One(nook, 8, usual, FurnitureKind.Rug, FurnitureKind.BlueRug, FurnitureKind.Runner), Pick(nook, 9, 2) == 0 ? (width / 2) - 1 : 1, depth - 3);
        _ = Pick(nook, 10, 3) switch
        {
            1 => Armchair(nook, width - 1, depth - 1),
            2 => Put(nook, FurnitureKind.Toys, width - 1, depth - 1),
            _ => Chair(nook, width - 1, depth - 1, false),
        };
        Put(nook, One(nook, 11, FurnitureKind.Basket, FurnitureKind.Luggage, FurnitureKind.Toys, FurnitureKind.Boxes), 0, depth - 1);
        if (width >= 6)
        {
            Row(nook, depth - 1, 2, 2, One(nook, 12, FurnitureKind.Plant, FurnitureKind.Palm, FurnitureKind.Bookshelf), One(nook, 13, FurnitureKind.Bookshelf, FurnitureKind.Plant, FurnitureKind.Cabinet));
        }

        Stand(nook, (width / 2) + 0.5f, depth - 1.5f, Facing.SouthWest);
    }

    private void Bathroom(Nook nook)
    {
        int width = nook.Width;
        if (Pick(nook, 1, 2) == 0)
        {
            Put(nook, FurnitureKind.Bathtub, 0, 0);
        }
        else
        {
            Right(width, x => Put(nook, FurnitureKind.Bathtub, x - 1, 0));
        }

        bool sinkFirst = Pick(nook, 2, 2) == 1;
        Left(width, x => Put(nook, sinkFirst ? FurnitureKind.Sink : FurnitureKind.Toilet, x, 0));
        Left(width, x => Put(nook, sinkFirst ? FurnitureKind.Toilet : FurnitureKind.Sink, x, 0));
        if (Pick(nook, 3, 3) != 2)
        {
            Right(width, x => Put(nook, FurnitureKind.Shower, x, 0));
        }

        Side(nook, 0, 2, 0, Pick(nook, 4, 3) switch
        {
            1 => [FurnitureKind.Cabinet, FurnitureKind.Basket],
            2 => [FurnitureKind.Washer, FurnitureKind.Plant],
            _ => [FurnitureKind.Basket, FurnitureKind.Washer],
        });
        if (nook.Room.Decor == 0)
        {
            Side(nook, width - 1, 2, 1, FurnitureKind.Cabinet, FurnitureKind.Plant);
        }
        else
        {
            Side(nook, width - 1, 2, 1, One(nook, 5, FurnitureKind.Plant, FurnitureKind.Basket, FurnitureKind.TrashBin, FurnitureKind.Palm));
        }

        Stand(nook, (width / 2) + 0.5f, 1.5f, Facing.NorthEast);
    }

    private void Restroom(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int x in Every(0, width, 1))
        {
            Put(nook, FurnitureKind.ToiletStall, x, 0);
        }

        Side(nook, 0, 2, 0, FurnitureKind.Sink);
        Side(nook, width - 1, 2, 1, FurnitureKind.Sink, FurnitureKind.TrashBin);
        Put(nook, FurnitureKind.TrashBin, 0, depth - 1);
        Put(nook, FurnitureKind.Plant, width - 1, depth - 1);
        Stand(nook, 1.5f, 2.5f, Facing.NorthWest);
    }

    private void DiningRoom(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        bool small = Pick(nook, 1, 2) == 1;
        foreach (int y in Every(2, depth - 1, 3))
        {
            foreach (int x in Every(2, width - 3, 3))
            {
                _ = small ? Table(nook, x + 1, y) : LongTable(nook, x, y);
            }
        }

        Row(nook, 0, 0, 1, Pick(nook, 2, 3) switch
        {
            1 => [FurnitureKind.Cabinet, FurnitureKind.Fireplace, FurnitureKind.Plant, FurnitureKind.Dresser],
            2 => [FurnitureKind.Palm, FurnitureKind.Dresser, FurnitureKind.Aquarium, FurnitureKind.GrandfatherClock],
            _ => [FurnitureKind.Dresser, FurnitureKind.GrandfatherClock, FurnitureKind.Cabinet, FurnitureKind.Plant],
        });
        Side(nook, 0, 2, 2, Pick(nook, 3, 3) switch
        {
            1 => [FurnitureKind.Plant, FurnitureKind.Cabinet],
            2 => [nook.Site == SiteKind.Mansion ? FurnitureKind.Statue : FurnitureKind.Plant, FurnitureKind.Palm],
            _ => [FurnitureKind.Candles, FurnitureKind.Palm],
        });
        Side(nook, width - 1, 2, 2, One(nook, 4, FurnitureKind.Plant, FurnitureKind.Candles, FurnitureKind.Palm), One(nook, 5, FurnitureKind.Plant, FurnitureKind.Basket));
        Stand(nook, (width / 2) + 0.5f, depth - 0.5f, Facing.NorthEast);
        Stand(nook, 1.5f, 1.5f, Facing.SouthEast);
    }

    private void Study(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Row(nook, 0, Pick(nook, 1, 3) switch
        {
            1 => [FurnitureKind.Cabinet, FurnitureKind.Bookshelf, FurnitureKind.Globe, FurnitureKind.Plant],
            2 => [FurnitureKind.Fireplace, FurnitureKind.Bookshelf, FurnitureKind.Aquarium],
            _ => [FurnitureKind.Bookshelf, FurnitureKind.Bookshelf, FurnitureKind.GrandfatherClock],
        });
        int desk = Pick(nook, 2, 2) == 0 ? (width / 2) - 1 : 1;
        _ = Desk(nook, desk, 2) || Desk(nook, 1, 2);
        Put(nook, One(nook, 3, FurnitureKind.Rug, FurnitureKind.BlueRug, FurnitureKind.Runner), (width / 2) - 1, depth - 3);
        Put(nook, One(nook, 4, FurnitureKind.Globe, FurnitureKind.Plant, FurnitureKind.Boxes), 1, depth - 2);
        _ = Armchair(nook, width - 2, depth - 2) || Armchair(nook, width - 1, 2);
        Side(nook, 0, 2, 1, FurnitureKind.FloorLamp, One(nook, 5, FurnitureKind.Cabinet, FurnitureKind.Bookshelf, FurnitureKind.Dresser), FurnitureKind.Plant);
        if (nook.Room.Decor == 0)
        {
            Side(nook, width - 1, 1, 1, FurnitureKind.Cabinet, FurnitureKind.Globe);
        }
        else
        {
            Side(nook, width - 1, 2, 2, One(nook, 6, FurnitureKind.Candles, FurnitureKind.Plant, FurnitureKind.Palm));
        }

        Stand(nook, 2.5f, depth - 0.5f, Facing.NorthEast);
    }

    private void Lounge(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Put(nook, FurnitureKind.Fireplace, Pick(nook, 1, 2) == 0 ? (width / 2) - 1 : width - 2, 0);
        Row(nook, 0, 0, 1, One(nook, 2, FurnitureKind.Bookshelf, FurnitureKind.Cabinet), One(nook, 3, FurnitureKind.Plant, FurnitureKind.Palm, FurnitureKind.GrandfatherClock), One(nook, 4, FurnitureKind.Aquarium, FurnitureKind.Dresser));
        Gathering(nook, 1, 2, width - 2, depth - 2, 4, 4);

        if (width >= 8)
        {
            _ = Piano(nook, width - 3, depth - 2) || Piano(nook, 1, depth - 2);
        }

        Side(nook, 0, 1, 2, FurnitureKind.FloorLamp, FurnitureKind.Palm);
        Side(nook, width - 1, 1, 2, FurnitureKind.GrandfatherClock, FurnitureKind.Plant);
        Stand(nook, (width / 2) + 0.5f, depth - 0.5f, Facing.NorthEast);
    }

    private void Diner(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int x in Every(1, width - 5, 2))
        {
            Serve(nook, x, 1);
        }

        // Seats first: the jukebox then goes wherever it does not shut off the way behind the counter.
        foreach (int y in Every(4, depth - 2, 3))
        {
            SideBooth(nook, 0, y);
        }

        foreach (int y in Every(5, depth - 1, 3))
        {
            foreach (int x in Every(5, width - 1, 3))
            {
                Table(nook, x, y);
            }
        }

        Table(nook, width - 1, 2);
        Right(width, x => Put(nook, FurnitureKind.Jukebox, x, 0));
        Side(nook, width - 1, 4, 2, FurnitureKind.Plant, FurnitureKind.CoatRack, FurnitureKind.VendingMachine);
        // A bench to wait for a table on.
        _ = Bench(nook, 2, depth - 1);
        Row(nook, depth - 1, 5, 4, FurnitureKind.Plant);
    }

    private void Barroom(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int x in Every(1, (width / 2) + 1, 2))
        {
            Serve(nook, x, 2);
        }

        Row(nook, 0, 0, 1, FurnitureKind.BottleShelf, FurnitureKind.BottleShelf, FurnitureKind.BottleShelf, FurnitureKind.Barrel);
        foreach (int y in Every(2, depth - 3, 4))
        {
            if (Put(nook, FurnitureKind.PoolTable, width - 5, y))
            {
                // Either side of the pool table, taking a shot.
                Stand(nook, width - 2.5f, y + 0.5f, Facing.NorthWest, Pose.Work);
                Stand(nook, width - 4.5f, y + 2.5f, Facing.NorthEast, Pose.Work);
            }
        }

        foreach (int y in Every(6, depth, 3))
        {
            foreach (int x in Every(2, width - 7, 3))
            {
                Table(nook, x, y);
            }
        }

        // Those who find no stool stand about with their drinks, behind the stools and between the tables.
        foreach (int x in Every(1, (width / 2) + 1, 2))
        {
            Stand(nook, x + 1f, 4.6f, Facing.NorthEast, Pose.Drink);
            Stand(nook, x + 1.5f, 7.5f, x % 4 == 1 ? Facing.SouthEast : Facing.NorthWest, Pose.Drink);
        }

        SideBooth(nook, 0, depth - 3);
        Side(nook, width - 1, 1, 1, FurnitureKind.Arcade, FurnitureKind.Jukebox, FurnitureKind.CoatRack, FurnitureKind.VendingMachine);
        Side(nook, 0, 4, 2, FurnitureKind.Barrel, FurnitureKind.Arcade);
    }

    private void Dancehall(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Right(width, x => Put(nook, FurnitureKind.Speaker, x, 0));
        Put(nook, FurnitureKind.Speaker, width - 1, depth - 2);
        Put(nook, FurnitureKind.Speaker, 0, 0);
        foreach (int y in Every(2, depth - 4, 2))
        {
            foreach (int x in Every(4, width - 5, 2))
            {
                Put(nook, FurnitureKind.DanceFloor, x, y);
                Dancer(nook, x + 0.6f, y + 0.7f, Facing.SouthEast);
                Dancer(nook, x + 1.4f, y + 1.2f, Facing.SouthWest);
            }
        }

        foreach (int y in Every(0, depth - 1, 3))
        {
            SideBooth(nook, 0, y);
        }

        foreach (int x in Every(4, width - 2, 3))
        {
            Table(nook, x, depth - 1);
        }

        Side(nook, width - 1, 2, 2, FurnitureKind.Speaker, FurnitureKind.RopePost, FurnitureKind.Palm);
    }

    private void Shop(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        IReadOnlyList<FurnitureKind> wares = nook.Site switch
        {
            SiteKind.PawnShop => [FurnitureKind.Goods, FurnitureKind.DisplayCase, FurnitureKind.ClothesRail],
            SiteKind.Hardware => [FurnitureKind.Goods, FurnitureKind.Goods, FurnitureKind.Workbench],
            SiteKind.Clinic => [FurnitureKind.Goods, FurnitureKind.DisplayCase],
            _ => [FurnitureKind.Goods, FurnitureKind.Goods, FurnitureKind.Produce],
        };
        _ = Counter(nook, width - 3, depth - 3) || Counter(nook, 1, depth - 3);
        Row(nook, 0, 0, 0, nook.Site switch
        {
            SiteKind.PawnShop => [FurnitureKind.Safe, FurnitureKind.DisplayCase, FurnitureKind.GrandfatherClock, FurnitureKind.Piano, FurnitureKind.Luggage],
            SiteKind.Hardware => [FurnitureKind.ToolChest, FurnitureKind.Goods, FurnitureKind.Barrel],
            SiteKind.Clinic => [FurnitureKind.Cabinet, FurnitureKind.Goods],
            _ => [FurnitureKind.Cooler],
        });
        foreach ((int y, int row) in Every(2, Math.Max(depth - 4, 5), 2).Select((y, row) => (y, row)))
        {
            foreach (int x in Every(1, width - 2, 3))
            {
                FurnitureKind ware = wares[(row + (x / 3)) % wares.Count];
                Place(
                    nook,
                    [Piece(nook, ware, x, y)],
                    [At(nook, SpotUse.Browse, x + 0.5f, y + 1.5f, Facing.NorthEast), At(nook, SpotUse.Browse, x + 1.5f, y + 1.5f, Facing.NorthEast)]);
            }
        }

        Side(nook, 0, 1, 1, nook.Site switch
        {
            SiteKind.PawnShop => [FurnitureKind.Globe, FurnitureKind.Television, FurnitureKind.Statue, FurnitureKind.CoatRack],
            SiteKind.Hardware => [FurnitureKind.Tyres, FurnitureKind.Barrel, FurnitureKind.Boxes],
            _ => [FurnitureKind.Cooler, FurnitureKind.VendingMachine],
        });
        Side(nook, width - 1, 1, 1, FurnitureKind.Boxes, FurnitureKind.Barrel, FurnitureKind.Plant);
        Row(nook, depth - 1, 1, 3, FurnitureKind.ShoppingCart, FurnitureKind.Plant);
    }

    private void Market(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int x in Every(2, width - 2, 3))
        {
            Register(nook, x, depth - 4);
        }

        Row(nook, 0, 0, 0, FurnitureKind.Cooler);
        foreach (int y in Every(2, depth - 6, 3))
        {
            foreach (int x in Every(2, width - 3, 2))
            {
                // An aisle across the middle, and one between every few shelves.
                if (x % 10 < 8 && y != depth / 2)
                {
                    Aisle(nook, x, y);
                }
            }
        }

        Side(nook, 0, 2, 0, FurnitureKind.Cooler, FurnitureKind.Cooler, FurnitureKind.Produce);
        Row(nook, depth - 1, 1, 1, FurnitureKind.ShoppingCart, FurnitureKind.ShoppingCart, FurnitureKind.CashMachine, FurnitureKind.VendingMachine, FurnitureKind.Plant);
        Work(nook, 1.5f, 1.5f, Facing.NorthEast, Pose.Browse);
        Work(nook, width - 1.5f, 1.5f, Facing.NorthEast, Pose.Browse);
    }

    private void Launderette(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(0, depth - 3, 3))
        {
            foreach (int x in Every(1, width - 4, 1))
            {
                if (Put(nook, FurnitureKind.Washer, x, y))
                {
                    Browse(nook, x + 0.5f, y + 1.5f, Facing.NorthEast, Pose.Search);
                }
            }
        }

        Work(nook, 1.5f, 2.5f, Facing.NorthWest);
        Side(nook, 0, 0, 0, FurnitureKind.Washer);
        foreach (int x in Every(2, width - 2, 4))
        {
            Bench(nook, x, depth - 1);
        }

        Table(nook, width - 1, depth - 2);
        Sofa(nook, width - 3, 0);
        Side(nook, width - 1, 1, 1, FurnitureKind.Basket, FurnitureKind.VendingMachine, FurnitureKind.Plant, FurnitureKind.Basket);
    }

    private void Storeroom(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Row(nook, 0, 0, 0, FurnitureKind.Boxes, FurnitureKind.Goods, FurnitureKind.Barrel, FurnitureKind.Boxes);
        foreach (int y in Every(2, depth - 1, 2))
        {
            foreach (int x in Every(2, width - 2, 3).Where(x => Roll(nook, (x * 31) + y, 5) != 0))
            {
                Put(nook, One(nook, (x * 17) + y, FurnitureKind.Boxes, FurnitureKind.Goods, FurnitureKind.Barrel, FurnitureKind.Boxes, FurnitureKind.Luggage), x + Roll(nook, (x * 13) + y, 2), y);
            }
        }

        Side(nook, 0, 2, 1, FurnitureKind.Barrel, FurnitureKind.Boxes);
        Side(nook, width - 1, 1, 1, FurnitureKind.Boxes, FurnitureKind.Luggage);
        Work(nook, 1.5f, depth - 0.5f, Facing.NorthEast, Pose.Search);
        Work(nook, (width / 2) + 0.5f, 1.5f, Facing.NorthEast, Pose.Search);
        Stand(nook, width - 1.5f, depth - 0.5f, Facing.NorthEast);
    }

    private void Racks(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(1, depth - 2, 4))
        {
            int x = 1;
            int bays = 0;
            while (x < width - 2)
            {
                // A cross aisle now and then, so that a long run does not shut one aisle off from the next.
                if (bays >= 2 + Roll(nook, (x * 7) + y, 3))
                {
                    x++;
                    bays = 0;
                }
                else if (Put(nook, FurnitureKind.StorageRack, x, y))
                {
                    if (Roll(nook, (x * 11) + y, 3) == 0)
                    {
                        Work(nook, x + 1f, y + 1.5f, Facing.NorthEast, Pose.Search);
                    }

                    x += 2;
                    bays++;
                }
                else
                {
                    x++;
                }
            }
        }

        Row(nook, depth - 1, 2, 3, FurnitureKind.Barrel, FurnitureKind.ShoppingCart, FurnitureKind.Pallet);
    }

    private void Loading(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(1, depth - 3, 4))
        {
            foreach (int x in Every(1, width - 2, 3))
            {
                if ((x + y) % 3 == 0)
                {
                    if (Put(nook, FurnitureKind.Forklift, x, y))
                    {
                        Work(nook, x + 0.5f, y + 2.5f, Facing.NorthEast);
                    }
                }
                else if (Put(nook, FurnitureKind.Pallet, x, y))
                {
                    Work(nook, x + 1f, y + 2.5f, Facing.NorthEast, Pose.Search);
                }
            }
        }

        Row(nook, 0, 0, 1, FurnitureKind.Boxes, FurnitureKind.Barrel);
        Side(nook, width - 1, 1, 1, FurnitureKind.Boxes, FurnitureKind.Barrel, FurnitureKind.Tyres);
    }

    private void Office(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(1, depth - 2, 3))
        {
            foreach (int x in Every(1, width - 2, 3))
            {
                Desk(nook, x, y);
            }
        }

        Row(nook, 0, 0, 1, FurnitureKind.Cabinet, FurnitureKind.Cabinet, FurnitureKind.Bookshelf, FurnitureKind.Copier, FurnitureKind.Plant);
        _ = Chair(nook, width - 1, depth - 1, false) || Chair(nook, 0, depth - 1, false);
        Side(nook, 0, 1, 2, FurnitureKind.WaterCooler, FurnitureKind.Cabinet, FurnitureKind.CoatRack);
        Side(nook, width - 1, 1, 2, FurnitureKind.TrashBin, FurnitureKind.Palm);
        Stand(nook, (width / 2) + 0.5f, depth - 0.5f, Facing.NorthEast);
    }

    private void Workshop(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(0, depth - 2, 3))
        {
            foreach (int x in Every(1, width - 2, 3))
            {
                if (Put(nook, FurnitureKind.Workbench, x, y))
                {
                    Work(nook, x + 1f, y + 1.5f, Facing.NorthEast, Pose.Hammer);
                }
            }
        }

        Side(nook, 0, 1, 1, FurnitureKind.ToolChest, FurnitureKind.Boxes, FurnitureKind.Tyres);
        Side(nook, width - 1, 1, 1, FurnitureKind.Barrel, FurnitureKind.ToolChest, FurnitureKind.Boxes);
        Stand(nook, 1.5f, depth - 0.5f, Facing.NorthEast);
    }

    private void Garage(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(2, depth - 3, 5))
        {
            foreach (int x in Every(2, width - 3, 5))
            {
                if (Put(nook, FurnitureKind.CarLift, x, y))
                {
                    Work(nook, x + 2.5f, y + 0.5f, Facing.NorthWest, Pose.Hammer);
                    Work(nook, x + 1f, y + 2.5f, Facing.NorthEast);
                    Put(nook, FurnitureKind.ToolChest, x + 3, y + 1);
                }
            }
        }

        Row(nook, 0, 0, 1, FurnitureKind.Workbench, FurnitureKind.Lockers, FurnitureKind.ToolChest, FurnitureKind.Tyres);
        Side(nook, width - 1, 1, 1, FurnitureKind.Tyres, FurnitureKind.Barrel, FurnitureKind.Boxes);
        Row(nook, depth - 1, 4, 4, FurnitureKind.Tyres, FurnitureKind.Barrel, FurnitureKind.Boxes);
    }

    private void Counters(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int x in Every(2, width - 3, 4))
        {
            Counter(nook, x, 2);
            Put(nook, FurnitureKind.RopePost, x + 1, 4);
            // Those waiting their turn stand in line beside the rope.
            Stand(nook, x + 0.5f, 4.5f, Facing.NorthEast);
            Stand(nook, x + 0.5f, 5.5f, Facing.NorthEast);
        }

        Row(nook, 0, 0, 1, nook.Site switch
        {
            SiteKind.Bank => [FurnitureKind.Safe, FurnitureKind.Cabinet, FurnitureKind.GrandfatherClock, FurnitureKind.Plant],
            SiteKind.Gym => [FurnitureKind.Cooler, FurnitureKind.VendingMachine, FurnitureKind.Dumbbells, FurnitureKind.Plant],
            SiteKind.PostOffice => [FurnitureKind.Mailboxes, FurnitureKind.Sorter, FurnitureKind.Plant],
            SiteKind.PoliceStation => [FurnitureKind.Cabinet, FurnitureKind.Flag, FurnitureKind.WaterCooler],
            _ => [FurnitureKind.Cabinet, FurnitureKind.Copier, FurnitureKind.Plant],
        });
        foreach (int x in Every(2, width - 3, 5))
        {
            Bench(nook, x, depth - 3);
        }

        Side(nook, 0, 1, 2, nook.Site switch
        {
            SiteKind.Bank => [FurnitureKind.CashMachine, FurnitureKind.CashMachine, FurnitureKind.Palm],
            SiteKind.PostOffice => [FurnitureKind.Mailboxes, FurnitureKind.Boxes, FurnitureKind.TrashBin],
            _ => [FurnitureKind.Plant, FurnitureKind.TrashBin, FurnitureKind.CoatRack],
        });
        Side(nook, width - 1, 1, 2, FurnitureKind.Palm, FurnitureKind.WaterCooler, FurnitureKind.VendingMachine);
        _ = Chair(nook, 1, depth - 1, false);
        _ = Chair(nook, 3, depth - 1, false);
        Stand(nook, width - 1.5f, depth - 1.5f, Facing.NorthWest);
        Stand(nook, (width / 2) + 0.5f, depth - 1.5f, Facing.NorthEast);
    }

    private void Chief(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Put(nook, FurnitureKind.Flag, 0, 0);
        Row(nook, 0, 1, 0, FurnitureKind.Bookshelf, FurnitureKind.Cabinet);
        Right(width, x => Put(nook, FurnitureKind.Flag, x, 0));
        _ = Desk(nook, (width / 2) - 1, 2) || Desk(nook, 1, 2);
        Put(nook, FurnitureKind.Rug, (width / 2) - 1, depth - 4);
        _ = Chair(nook, (width / 2) - 1, depth - 3, false);
        _ = Chair(nook, (width / 2) + 1, depth - 3, false);
        _ = Sofa(nook, 1, depth - 1) || Sofa(nook, width - 3, depth - 1);
        Side(nook, 0, 2, 2, FurnitureKind.Globe, FurnitureKind.Palm, FurnitureKind.GrandfatherClock);
        Side(nook, width - 1, 2, 2, FurnitureKind.Aquarium, FurnitureKind.CoatRack);
        Stand(nook, width - 1.5f, depth - 0.5f, Facing.NorthWest);
    }

    private void Council(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Left(width, x => Put(nook, FurnitureKind.Flag, x, 0));
        Right(width, x => Put(nook, FurnitureKind.Flag, x, 0));
        Row(nook, 0, 1, 1, FurnitureKind.Cabinet, FurnitureKind.Plant);
        Put(nook, FurnitureKind.Pulpit, (width / 2) - 1, 1);
        Work(nook, (width / 2) + 0.5f, 1.5f, Facing.SouthWest, Pose.Talk);
        foreach (int y in Every(3, depth - 1, 3))
        {
            foreach (int x in Every(1, width - 2, 3))
            {
                LongTable(nook, x, y);
            }
        }

        Side(nook, 0, 1, 2, FurnitureKind.WaterCooler, FurnitureKind.Palm);
        Side(nook, width - 1, 1, 2, FurnitureKind.Plant, FurnitureKind.TrashBin);
    }

    private void Bay(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        int x = (width / 2) - 1;
        int y = (depth / 2) - 1;
        if (Put(nook, FurnitureKind.FireTruck, x, y))
        {
            Work(nook, x + 0.5f, y - 0.5f, Facing.SouthWest);
            Work(nook, x + 1.5f, y + 1.5f, Facing.NorthEast, Pose.Hammer);
            Work(nook, x + 3.5f, y + 0.5f, Facing.NorthWest);
        }

        Row(nook, 0, 0, 0, FurnitureKind.Lockers, FurnitureKind.Lockers, FurnitureKind.Workbench, FurnitureKind.ToolChest);
        Put(nook, FurnitureKind.Pole, 1, depth / 2);
        foreach (int along in Every(3, width - 3, 4))
        {
            if (Put(nook, FurnitureKind.Workbench, along, 3))
            {
                Work(nook, along + 1f, 4.5f, Facing.NorthEast, Pose.Hammer);
            }

            Bench(nook, along, depth - 4);
        }

        Side(nook, width - 1, 1, 1, FurnitureKind.Tyres, FurnitureKind.Barrel, FurnitureKind.Boxes, FurnitureKind.ToolChest);
        Row(nook, depth - 1, 2, 3, FurnitureKind.Barrel, FurnitureKind.Boxes);
    }

    private void Mess(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Row(nook, 0, 0, 0, FurnitureKind.Fridge, FurnitureKind.Sink, FurnitureKind.KitchenCounter);
        Right(width, x => Stove(nook, x, 0));
        foreach (int y in Every(3, depth - 1, 3))
        {
            foreach (int x in Every(2, width - 3, 3))
            {
                LongTable(nook, x, y);
            }
        }

        _ = Sofa(nook, 0, depth - 1) || Table(nook, width - 1, depth - 1);
        Side(nook, 0, 2, 2, FurnitureKind.VendingMachine, FurnitureKind.TrashBin);
        Side(nook, width - 1, 2, 2, FurnitureKind.WaterCooler, FurnitureKind.Plant);
        Stand(nook, (width / 2) + 0.5f, 1.5f, Facing.NorthEast);
    }

    private void Auditorium(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        int sections = Math.Max(1, (width - 2) / 3);
        int start = (width - (sections * 3)) / 2;
        foreach (int section in Enumerable.Range(0, sections))
        {
            FurnitureKind kind = sections == 1 ? FurnitureKind.Screen : section == 0 ? FurnitureKind.ScreenLeft : section == sections - 1 ? FurnitureKind.ScreenRight : FurnitureKind.ScreenMiddle;
            Put(nook, kind, start + (section * 3), 0);
        }

        Put(nook, FurnitureKind.Speaker, 0, 0);
        Put(nook, FurnitureKind.Speaker, width - 1, 0);
        // The seats fill the width but for a hall down the middle and one along either wall.
        int hall = width / 2;
        foreach (int y in Every(3, depth - 1, 2))
        {
            Block(nook, 1, hall, y);
            Block(nook, hall + 1, width - 1, y);
        }
    }

    private void Block(Nook nook, int from, int before, int y)
    {
        int x = from;
        while (x < before)
        {
            int count = Math.Min(3, before - x);
            Seats(nook, x, y, count);
            x += count;
        }
    }

    private void Foyer(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int x in Every(2, width / 2, 3))
        {
            Counter(nook, x, 3);
            Put(nook, FurnitureKind.RopePost, x + 1, 5);
        }

        Row(nook, 0, 0, 2, FurnitureKind.Popcorn, FurnitureKind.Cooler, FurnitureKind.VendingMachine, FurnitureKind.Plant);
        foreach (int x in Every((width / 2) + 1, width - 2, 2))
        {
            Place(nook, [Piece(nook, FurnitureKind.Arcade, x, 3)], [At(nook, SpotUse.Browse, x + 0.5f, 4.5f, Facing.NorthEast, Pose.Type)]);
        }

        Gathering(nook, 3, depth - 6, width - 3, depth - 2, 5, 3);

        Side(nook, 0, 2, 2, FurnitureKind.Popcorn, FurnitureKind.Palm, FurnitureKind.TrashBin);
        Side(nook, width - 1, 2, 2, FurnitureKind.Arcade, FurnitureKind.CashMachine, FurnitureKind.Palm);
        Stand(nook, (width / 2) + 0.5f, depth - 1.5f, Facing.NorthEast);
        Stand(nook, (width / 2) - 1.5f, depth - 1.5f, Facing.NorthEast);
    }

    private void Classroom(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Work(nook, (width / 2) + 0.5f, 1.5f, Facing.SouthWest, Pose.Talk);
        Desk(nook, 1, 0);
        Right(width, x => Put(nook, FurnitureKind.Bookshelf, x - 1, 0));
        Right(width, x => Put(nook, FurnitureKind.Globe, x, 0));
        foreach (int y in Every(3, depth - 1, 2))
        {
            foreach (int x in Every(1, width - 1, 2))
            {
                Place(nook, [Piece(nook, FurnitureKind.SchoolDesk, x, y)], [At(nook, SpotUse.Seat, x + 0.5f, y + 1.3f, Facing.NorthEast, Pose.Read, raise: 3)]);
            }
        }

        Side(nook, 0, 1, 2, FurnitureKind.Cabinet, FurnitureKind.Plant, FurnitureKind.CoatRack);
        Side(nook, width - 1, 2, 3, FurnitureKind.TrashBin, FurnitureKind.Bookshelf);
    }

    private void Stacks(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(0, depth - 1, 2))
        {
            foreach (int x in Every(0, width - 1, 3))
            {
                Place(nook, [Piece(nook, FurnitureKind.Bookshelf, x, y)], [At(nook, SpotUse.Browse, x + 1f, y + 1.5f, Facing.NorthEast, Pose.Read)]);
            }
        }

        Side(nook, width - 1, 1, 2, FurnitureKind.FloorLamp, FurnitureKind.Globe, FurnitureKind.Plant);
        Work(nook, width - 1.5f, depth - 0.5f, Facing.NorthEast, Pose.Browse);
    }

    private void Reading(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(2, depth - 1, 3))
        {
            foreach (int x in Every(2, width - 3, 4))
            {
                LongTable(nook, x, y);
                Put(nook, FurnitureKind.FloorLamp, x + 2, y);
            }
        }

        _ = Desk(nook, width - 3, 0) || Desk(nook, width - 3, depth - 3);
        Row(nook, 0, 0, 1, FurnitureKind.Bookshelf, FurnitureKind.Bookshelf, FurnitureKind.Globe, FurnitureKind.Plant);
        Side(nook, 0, 1, 1, FurnitureKind.Bookshelf, FurnitureKind.Plant);
        Side(nook, width - 1, 2, 2, FurnitureKind.Palm, FurnitureKind.GrandfatherClock);
        _ = Armchair(nook, 1, depth - 1);
        _ = Armchair(nook, width - 2, depth - 1);
    }

    private void Surgery(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(0, depth - 2, 5))
        {
            if (Place(nook, [Piece(nook, FurnitureKind.HospitalBed, 1, y)], [At(nook, SpotUse.Bed, 1.5f, y + 1.1f, Facing.SouthWest, raise: 8)]))
            {
                Put(nook, FurnitureKind.Monitor, 2, y);
                Work(nook, 2.5f, y + 1.5f, Facing.NorthWest);
                Put(nook, FurnitureKind.Curtain, 1, y + 3);
            }

            _ = Desk(nook, width - 3, y + 1);
            _ = Chair(nook, width - 2, y + 3, false);
        }

        Row(nook, 0, 3, 0, FurnitureKind.Cabinet, FurnitureKind.Sink, FurnitureKind.Cabinet);
        Side(nook, 0, 3, 2, FurnitureKind.Cabinet, FurnitureKind.TrashBin);
        Side(nook, width - 1, 3, 2, FurnitureKind.Plant, FurnitureKind.Cabinet, FurnitureKind.WaterCooler);
        _ = Chair(nook, 0, depth - 1, false);
    }

    private void Ward(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int y in Every(0, depth - 3, 4))
        {
            foreach (int x in Every(1, width - 1, 3))
            {
                if (Place(nook, [Piece(nook, FurnitureKind.HospitalBed, x, y)], [At(nook, SpotUse.Bed, x + 0.5f, y + 1.1f, Facing.SouthWest, raise: 8)]))
                {
                    Put(nook, FurnitureKind.Monitor, x + 1, y);
                    Work(nook, x + 1.5f, y + 1.5f, Facing.NorthWest);
                }
            }
        }

        Side(nook, 0, 1, 2, FurnitureKind.Cabinet, FurnitureKind.Curtain, FurnitureKind.Sink);
        Side(nook, width - 1, 1, 2, FurnitureKind.Cabinet, FurnitureKind.WaterCooler, FurnitureKind.Plant);
        _ = Chair(nook, width - 2, depth - 1, false);
        _ = Chair(nook, 1, depth - 1, false);
    }

    private void Waiting(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        _ = Counter(nook, 1, 2) || Desk(nook, 0, 0);
        Row(nook, 0, 0, 1, FurnitureKind.Cabinet, FurnitureKind.Aquarium, FurnitureKind.Plant, FurnitureKind.WaterCooler);
        Gathering(nook, 2, 3, width - 3, depth - 2, 4, 4);
        foreach (int x in Every(1, width - 1, 2).Where(x => Roll(nook, x, 4) != 0))
        {
            Chair(nook, x, depth - 1, false);
        }

        Side(nook, 0, 4, 2, FurnitureKind.VendingMachine, FurnitureKind.Palm, FurnitureKind.TrashBin);
        Side(nook, width - 1, 1, 2, FurnitureKind.Palm, FurnitureKind.CoatRack, FurnitureKind.FloorLamp);
        Stand(nook, (width / 2) + 0.5f, depth - 1.5f, Facing.NorthEast);
    }

    private void Studio(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        Put(nook, FurnitureKind.Speaker, 0, 0);
        Right(width, x => Put(nook, FurnitureKind.Speaker, x, 0));
        Row(nook, 0, 1, 0, FurnitureKind.EquipmentRack);
        foreach (int y in Every(2, depth - 3, 3))
        {
            Place(nook, [Piece(nook, FurnitureKind.RadioDesk, (width / 2) - 1, y)], [At(nook, SpotUse.Work, width / 2, y + 1.5f, Facing.NorthEast, Pose.Talk)]);
        }

        _ = Sofa(nook, width - 3, depth - 1) || Sofa(nook, 1, depth - 1);
        Side(nook, 0, 1, 1, FurnitureKind.EquipmentRack, FurnitureKind.Cabinet);
        Side(nook, width - 1, 1, 2, FurnitureKind.Speaker, FurnitureKind.Plant, FurnitureKind.WaterCooler);
    }

    private void Factory(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach ((int y, int row) in Every(2, depth - 2, 4).Select((y, row) => (y, row)))
        {
            foreach (int x in Every(2, width - 2, 4))
            {
                if (row % 2 == 1)
                {
                    foreach (int along in new[] { 0, 2 })
                    {
                        if (Put(nook, FurnitureKind.Conveyor, x + along - 1, y))
                        {
                            Work(nook, x + along, y + 1.5f, Facing.NorthEast);
                        }
                    }
                }
                else if (Put(nook, FurnitureKind.Machine, x, y))
                {
                    Work(nook, x + 1f, y + 2.5f, Facing.NorthEast);
                    Work(nook, x + 2.5f, y + 1f, Facing.NorthWest);
                }
            }
        }

        Row(nook, 0, 0, 2, FurnitureKind.Boxes, FurnitureKind.Barrel, FurnitureKind.ToolChest);
        Side(nook, width - 1, 1, 2, FurnitureKind.Barrel, FurnitureKind.Boxes);
        Side(nook, 0, 1, 3, FurnitureKind.Barrel, FurnitureKind.TrashBin);
    }

    // The painted circle is four cells across; its places ring its middle.
    private void Circle(Nook nook, Vector2I corner)
    {
        // A floor has one painted circle, the first room's.
        nook.Floor.Circle ??= nook.Room.Area.Position + corner;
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
        int depth = nook.Depth;
        Put(nook, FurnitureKind.Altar, (width / 2) - 1, 1);
        Put(nook, FurnitureKind.Candles, (width / 2) - 2, 1);
        Put(nook, FurnitureKind.Candles, (width / 2) + 1, 1);
        Put(nook, FurnitureKind.Pulpit, width - 3, 2);
        Put(nook, FurnitureKind.Font, 2, 3);
        Put(nook, FurnitureKind.Organ, 1, 0);
        Row(nook, 0, 3, 1, FurnitureKind.Statue, FurnitureKind.Candles);
        Work(nook, (width / 2) + 0.5f, 2.4f, Facing.SouthWest, Pose.Talk);
        Work(nook, width - 2.5f, 1.5f, Facing.SouthWest, Pose.Talk);
        foreach (int y in Every(5, depth - 2, 2))
        {
            Pew(nook, (width / 2) - 4, y);
            Pew(nook, (width / 2) + 1, y);
        }

        foreach (int y in Every(3, depth, 1))
        {
            Put(nook, FurnitureKind.Runner, (width / 2) - 1, y);
            Put(nook, FurnitureKind.Runner, width / 2, y);
        }

        Side(nook, 0, 5, 3, FurnitureKind.Candles, FurnitureKind.Statue);
        Side(nook, width - 1, 5, 3, FurnitureKind.Candles, FurnitureKind.Palm);
    }

    // Shut in on every side, so nothing in it need be walked to.
    private void Lockup(Nook nook)
    {
        int width = nook.Width;
        int depth = nook.Depth;
        foreach (int x in Every(0, width, 3))
        {
            nook.Floor.Add(Piece(nook, FurnitureKind.Bed, x, 0));
            nook.Floor.Add(Piece(nook, FurnitureKind.Toilet, x + 1, 0));
        }

        nook.Floor.Add(Piece(nook, FurnitureKind.Bench, 1, depth - 1));
        foreach (int index in Enumerable.Range(0, 20))
        {
            Vector2 place = new(1.5f + ((index % 5) * ((width - 3) / 4f)), 3.5f + ((index / 5) * ((depth - 5) / 3f)));
            nook.Floor.Spots.Add(At(nook, SpotUse.Cell, place.X, place.Y, Facing.SouthWest));
        }
    }

    // Along a wall from left to right, one after another in turn, wherever each can go.
    // A choice for a room of somebody's home, the same every time it is made; any other room takes the first.
    private int Pick(Nook nook, int choice, int options)
    {
        Room room = nook.Room;
        uint mixed = (uint)((room.Decor * 73856093) ^ (room.Area.Position.X * 19349663) ^ (room.Area.Position.Y * 83492791) ^ ((nook.Level + 1) * 6291469) ^ (choice * 50331653));
        return room.Decor == 0 ? 0 : (int)((mixed * 2654435761u >> 16) % (uint)options);
    }

    // A choice that varies from room to room and place to place in every kind of room, the same every time it is made.
    private int Roll(Nook nook, int choice, int options)
    {
        Room room = nook.Room;
        uint mixed = (uint)((room.Decor * 73856093) ^ (room.Area.Position.X * 19349663) ^ (room.Area.Position.Y * 83492791) ^ ((nook.Level + 1) * 6291469) ^ (choice * 50331653) ^ ((int)nook.Site * 2654435));
        mixed = (mixed ^ (mixed >> 15)) * 2246822519u;
        mixed = (mixed ^ (mixed >> 13)) * 3266489917u;
        return (int)((mixed ^ (mixed >> 16)) % (uint)options);
    }

    private FurnitureKind One(Nook nook, int choice, params IReadOnlyList<FurnitureKind> kinds)
        => kinds[Pick(nook, choice, kinds.Count)];

    // Against the back wall, ending at the cell given.
    private bool Feature(Nook nook, FurnitureKind kind, int x)
        => kind == FurnitureKind.Piano ? Piano(nook, x - 1, 0) : Put(nook, kind, x - kind.Size.X + 1, 0);

    private void Row(Nook nook, int y, int from, int gap, params IReadOnlyList<FurnitureKind> kinds)
    {
        int next = 0;
        int x = from;
        while (x < nook.Width)
        {
            FurnitureKind kind = kinds[next % kinds.Count];
            if (Put(nook, kind, x, y))
            {
                x += kind.Size.X + gap;
                next++;
            }
            else
            {
                x++;
            }
        }
    }

    private void Row(Nook nook, int y, params IReadOnlyList<FurnitureKind> kinds)
        => Row(nook, y, 0, 0, kinds);

    // Down a side wall from the back, each turned to stand along it. Turning points a front away from the left wall
    // but into the right one, so there a piece with a front stands as drawn, clear of the next so as to be seen, and
    // one too long to stand so is left out.
    private void Side(Nook nook, int x, int from, int gap, params IReadOnlyList<FurnitureKind> kinds)
    {
        bool rightHand = x > 0 && x == nook.Width - 1;
        List<FurnitureKind> fitting = [.. kinds.Where(kind => !rightHand || !kind.Fronted || kind.Size.X == 1)];
        int next = 0;
        int y = from;
        while (fitting.Count > 0 && y < nook.Depth)
        {
            FurnitureKind kind = fitting[next % fitting.Count];
            bool asDrawn = rightHand && kind.Fronted;
            if (Put(nook, kind, x, y, !asDrawn))
            {
                y += kind.Size.X + (asDrawn ? Math.Max(1, gap) : gap);
                next++;
            }
            else
            {
                y++;
            }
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

        foreach (Furnishing piece in pieces)
        {
            nook.Floor.Add(piece);
        }

        if (solid.Count > 0 && !Walkable(nook, spots))
        {
            nook.Floor.TakeBack(pieces.Count);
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

    private bool Dancer(Nook nook, float x, float y, Facing facing)
        => Place(nook, [], [At(nook, SpotUse.Dance, x, y, facing, Pose.Dance)]);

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

    private bool DoubleBed(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.DoubleBed, x, y)],
            [At(nook, SpotUse.Bed, x + 0.5f, y + 1.1f, Facing.SouthWest, raise: 8), At(nook, SpotUse.Bed, x + 1.5f, y + 1.1f, Facing.SouthWest, raise: 8)]);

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

    // Cinema seats in a row, of one to three, each looking at the screen.
    private bool Seats(Nook nook, int x, int y, int count)
        => Place(
            nook,
            [Piece(nook, count switch { 3 => FurnitureKind.SeatRow, 2 => FurnitureKind.SeatPair, _ => FurnitureKind.SingleSeat }, x, y)],
            [.. Enumerable.Range(0, count).Select(place => At(nook, SpotUse.Seat, x + place + 0.5f, y + 0.5f, Facing.NorthEast, raise: 5))]);

    // Seats about a low table, in one of several arrangements, with the back left corner at the cell given.
    private bool Gather(Nook nook, int x, int y, int style)
        => style switch
        {
            0 => Sofa(nook, x, y) && Put(nook, FurnitureKind.CoffeeTable, x, y + 1) && Armchair(nook, x + 2, y + 1),
            1 => Armchair(nook, x, y) && Armchair(nook, x + 2, y) && Put(nook, FurnitureKind.CoffeeTable, x + 1, y),
            2 => Sofa(nook, x, y) && Put(nook, FurnitureKind.FloorLamp, x + 2, y),
            3 => Bench(nook, x, y) && Put(nook, FurnitureKind.Palm, x + 2, y),
            4 => Armchair(nook, x, y) && Put(nook, FurnitureKind.CoffeeTable, x, y + 1) && Put(nook, FurnitureKind.Plant, x + 1, y),
            5 => Sofa(nook, x, y) && Put(nook, FurnitureKind.BlueRug, x, y + 1) && Put(nook, FurnitureKind.CoffeeTable, x + 1, y + 1),
            6 => Table(nook, x + 1, y + 1),
            _ => Sofa(nook, x, y) && Put(nook, FurnitureKind.Rug, x, y + 1) && Put(nook, FurnitureKind.CoffeeTable, x, y + 1) && Armchair(nook, x + 2, y + 1),
        };

    // Seating groups scattered over a stretch of floor: each is nudged off the grid, some are left out, and no
    // two beside or above one another are alike.
    private void Gathering(Nook nook, int left, int top, int right, int bottom, int pitchX, int pitchY)
    {
        Dictionary<(int Column, int Row), int> styles = [];
        int row = 0;
        for (int y = top; y < bottom; y += pitchY)
        {
            int column = 0;
            for (int x = left; x < right; x += pitchX)
            {
                int seed = (x * 31) + (y * 7);
                int style = Roll(nook, seed, 8);
                while (styles.GetValueOrDefault((column - 1, row), -1) == style || styles.GetValueOrDefault((column, row - 1), -1) == style)
                {
                    style = (style + 1) % 8;
                }

                if (Roll(nook, seed + 1, 5) != 0 && Gather(nook, x + Roll(nook, seed + 2, 2), y + Roll(nook, seed + 3, 2), style))
                {
                    styles[(column, row)] = style;
                }

                column++;
            }

            row++;
        }
    }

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

    private bool Bench(Nook nook, int x, int y)
        => Place(
            nook,
            [Piece(nook, FurnitureKind.Bench, x, y)],
            [At(nook, SpotUse.Seat, x + 0.5f, y + 0.6f, Facing.SouthWest, raise: 5), At(nook, SpotUse.Seat, x + 1.5f, y + 0.6f, Facing.SouthWest, raise: 5)]);

    private bool Piano(Nook nook, int x, int y)
        => Place(nook, [Piece(nook, FurnitureKind.Piano, x, y)], [At(nook, SpotUse.Work, x + 1f, y + 1.3f, Facing.NorthEast, Pose.Type, sits: true)]);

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
