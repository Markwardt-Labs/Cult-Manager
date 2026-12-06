namespace Markwardt.CultManager;

internal sealed class InteriorTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
    }

    [Test]
    public void LargePiecesRefuseWhatDoesNotGoWithThemOnTheWall()
    {
        FurnitureKind.Fridge.Suits(WallLook.Shelf).ShouldBeFalse();
        FurnitureKind.Fireplace.Suits(WallLook.Poster).ShouldBeFalse();
        FurnitureKind.Fireplace.Suits(WallLook.Picture).ShouldBeTrue();
        FurnitureKind.Bookshelf.Suits(WallLook.Shelf).ShouldBeTrue();
        FurnitureKind.Chair.Suits(WallLook.Poster).ShouldBeTrue();
    }

    [Test]
    public void EveryAnimatedPieceHasItsOwnRowOfFramesOnTheSheet()
    {
        int[] rows = [.. Enum.GetValues<FurnitureKind>().Select(kind => kind.Animation).Where(row => row >= 0).Order()];
        rows.ShouldBe(Enumerable.Range(0, rows.Length));
        Image sheet = Image.LoadFromFile("res://Assets/Interior/Animations.png");
        sheet.GetHeight().ShouldBe(rows.Length * 80);
        sheet.GetWidth().ShouldBe(7 * 64);
    }

    [Test]
    public void ATentCannotBeLookedInto()
    {
        IInteriors interiors = rig.Get<IInteriors>();
        Site tent = rig.Session.Town.First(SiteKind.Tent);

        interiors.Enterable(tent.Id).ShouldBeFalse();
        interiors.Enterable(rig.Session.Town.First(SiteKind.Trailer).Id).ShouldBeTrue();
    }

    [Test]
    public void EveryFloorOfEveryBuildingCanBeWalked()
    {
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        // Everything wrong with every kind is gathered, to be put right at once.
        List<string> wrong = [];
        foreach (SiteType type in rig.Get<ISiteCatalog>().All.Concat(rig.Get<ISiteCatalog>().Metropolis).Where(type => !type.Outdoor && type.Kind != SiteKind.Tent))
        {
            bool home = type.Kind is SiteKind.Motel or SiteKind.Apartments or SiteKind.Headquarters;
            foreach (int sanctum in type.Kind == SiteKind.Headquarters ? new[] { 3, 4, 5, 6 } : [2])
            {
                foreach ((bool seat, bool fitted) in home ? new[] { (false, false), (true, false), (true, true) } : [(false, false)])
                {
                    List<int> lodgers = [.. Enumerable.Range(1, type.Kind == SiteKind.Headquarters ? 0 : type.Residents)];
                    BuildingPlan plan = planner.Plan(type, sanctum, seat, lodgers, upgrades: fitted && type.Kind == SiteKind.Headquarters ? Enum.GetValues<Upgrade>() : null);
                    wrong.AddRange(Faults(plan, lodgers).Select(fault => $"{type.Kind} {sanctum}{(seat ? " as home" : string.Empty)}{(fitted ? " fitted" : string.Empty)}: {fault}"));
                    if (type.Kind != SiteKind.Trailer && (plan.Width < type.Width || plan.Depth < type.Depth))
                    {
                        wrong.Add($"{type.Kind} is only {plan.Width}x{plan.Depth} on a {type.Width}x{type.Depth} lot");
                    }
                }
            }
        }

        wrong.ShouldBeEmpty(string.Join("; ", wrong));
    }

    [Test]
    public void EachRoomFittedToTheHomeAddsARoomOfItsOwn()
    {
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        IHomeAnnexes annexes = rig.Get<IHomeAnnexes>();
        SiteType home = rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.Headquarters);
        foreach (int sanctum in new[] { 3, 4, 5, 6 })
        {
            BuildingPlan bare = planner.Plan(home, sanctum, true, upgrades: []);
            BuildingPlan fitted = planner.Plan(home, sanctum, true, upgrades: Enum.GetValues<Upgrade>());
            int rooms = Enum.GetValues<Upgrade>().Count(upgrade => annexes.Room(upgrade) is not null);
            fitted.Width.ShouldBeGreaterThan(bare.Width);
            fitted.Floors[0].Rooms.Count.ShouldBe(bare.Floors[0].Rooms.Count + rooms);
            fitted.Floors[0].Rooms.Select(room => room.Use).ShouldContain(RoomUse.Press);
            fitted.Floors[0].Rooms.Take(bare.Floors[0].Rooms.Count).Select(room => room.Use).ShouldBe(bare.Floors[0].Rooms.Select(room => room.Use));
            fitted.Heart.ShouldBe(bare.Heart);
            fitted.Floors.Count.ShouldBe(bare.Floors.Count);
        }
    }

    [Test]
    public void EveryDoorHangsInAGapBetweenTwoRooms()
    {
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        int hung = 0;
        foreach (SiteType type in rig.Get<ISiteCatalog>().All.Where(type => !type.Outdoor && type.Kind is not (SiteKind.Headquarters or SiteKind.Tent)))
        {
            foreach (FloorPlan floor in planner.Plan(type, 2, false, [.. Enumerable.Range(1, type.Residents)]).Floors)
            {
                foreach ((Vector2I first, Vector2I second) in floor.Doors)
                {
                    floor.Doorways.ShouldContain((first, second), type.Kind.ToString());
                    (first.DistanceSquaredTo(second) == 1).ShouldBeTrue(type.Kind.ToString());
                    floor.RoomAt(first).ShouldNotBe(floor.RoomAt(second), type.Kind.ToString());
                    hung++;
                }
            }
        }

        hung.ShouldBeGreaterThan(0);
    }

    [Test]
    public void OnlyASideWallIsEverLeftOut()
    {
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        foreach (SiteType type in rig.Get<ISiteCatalog>().All.Where(type => !type.Outdoor && type.Kind is not (SiteKind.Headquarters or SiteKind.Tent)))
        {
            foreach (FloorPlan floor in planner.Plan(type, 2, false, [.. Enumerable.Range(1, type.Residents)]).Floors)
            {
                foreach ((Vector2I first, Vector2I second) in floor.Doorways.Where(way => way.Item1.X == way.Item2.X))
                {
                    floor.Doors.ShouldContain((first, second), $"{type.Kind} {first}");
                }
            }
        }
    }

    [Test]
    public void EachCinemaHallHasOneWideScreenAndSeatsAcrossItsWidth()
    {
        SiteType cinema = rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.Cinema);
        FloorPlan floor = rig.Get<IInteriorPlanner>().Plan(cinema, 2, false, []).Floors[0];
        List<Room> halls = [.. floor.Rooms.Where(room => room.Use == RoomUse.Screen)];
        halls.Count.ShouldBe(2);
        foreach (Room hall in halls)
        {
            List<Furnishing> inside = [.. floor.Furnishings.Where(piece => hall.Area.HasPoint(piece.Cell))];
            inside.Count(piece => piece.Kind == FurnitureKind.ScreenLeft).ShouldBe(1);
            inside.Count(piece => piece.Kind == FurnitureKind.ScreenRight).ShouldBe(1);
            inside.Any(piece => piece.Kind == FurnitureKind.Screen || piece.Kind == FurnitureKind.Pew).ShouldBeFalse();
            IEnumerable<IGrouping<int, Furnishing>> rows = inside.Where(piece => piece.Kind == FurnitureKind.SeatRow || piece.Kind == FurnitureKind.SeatPair || piece.Kind == FurnitureKind.SingleSeat).GroupBy(piece => piece.Cell.Y);
            rows.ShouldNotBeEmpty();
            rows.ShouldAllBe(row => row.Sum(piece => piece.Size.X) >= hall.Area.Size.X - 3);
        }
    }

    [Test]
    public void HoweverAHomeIsDrawnItCanBeWalkedAndSleptIn()
    {
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        List<string> wrong = [];
        // Enough of each kind to go through every way its layouts have of being drawn.
        foreach ((SiteKind kind, int homes) in new[]
        {
            (SiteKind.House1, 72), (SiteKind.House2, 64), (SiteKind.House3, 72), (SiteKind.House4, 144), (SiteKind.Trailer, 36),
            (SiteKind.Mansion, 12), (SiteKind.Apartments, 5), (SiteKind.Motel, 2),
        })
        {
            SiteType type = rig.Get<ISiteCatalog>().All.First(type => type.Kind == kind);
            List<int> lodgers = [.. Enumerable.Range(1, type.Residents)];
            for (int home = 0; home < homes; home++)
            {
                BuildingPlan plan = planner.Plan(type, 2, false, lodgers, home: home);
                wrong.AddRange(Faults(plan, lodgers).Select(fault => $"{kind} {home}: {fault}"));
            }
        }

        // The cult's own room is kept in whichever flat or unit the town makes of it.
        foreach ((SiteKind kind, int towns) in new[] { (SiteKind.Apartments, 48), (SiteKind.Motel, 10) })
        {
            SiteType type = rig.Get<ISiteCatalog>().All.First(type => type.Kind == kind);
            List<int> lodgers = [.. Enumerable.Range(1, type.Residents)];
            for (int town = 0; town < towns; town++)
            {
                BuildingPlan plan = planner.Plan(type, 2, true, lodgers, town: town);
                wrong.AddRange(Faults(plan, lodgers).Select(fault => $"{kind} as home in town {town}: {fault}"));
            }
        }

        wrong.Take(20).ShouldBeEmpty(string.Join("; ", wrong.Take(20)));
    }

    [Test]
    public void NoTwoHomesFlatsOrRoomsToLetAreAlike()
    {
        IInteriors interiors = rig.Get<IInteriors>();
        SiteKind[] kinds = [SiteKind.House1, SiteKind.House2, SiteKind.House3, SiteKind.House4, SiteKind.Trailer, SiteKind.Mansion, SiteKind.Apartments, SiteKind.Motel];
        foreach (SiteKind kind in kinds)
        {
            List<BuildingPlan> plans = [.. rig.Session.Town.Sites.Where(site => site.Kind == kind).Select(site => interiors.Plan(site.Id))];
            // Whole homes, or each lodging of several in a building.
            List<(string Rooms, string Things)> homes = kind is SiteKind.Apartments or SiteKind.Motel
                ? [.. plans.SelectMany(plan => plan.Floors.SelectMany(floor => floor.Rooms.Where(room => room.Suite > 0).GroupBy(room => room.Suite).Select(suite => Told(floor, [.. suite]))))]
                : [.. plans.Select(plan => string.Join('/', plan.Floors.Select(floor => Told(floor, floor.Rooms).Rooms))).Zip(plans.Select(plan => string.Join('/', plan.Floors.Select(floor => Told(floor, floor.Rooms).Things))))];

            homes.Select(home => home.Things).ShouldBeUnique($"{kind}");
            homes.Select(home => home.Rooms).ShouldBeUnique($"{kind}");
        }

        // The rooms of a lodging, and what is in them, measured from its own back corner.
        static (string Rooms, string Things) Told(FloorPlan floor, IReadOnlyList<Room> rooms)
        {
            Vector2I corner = new(rooms.Min(room => room.Area.Position.X), rooms.Min(room => room.Area.Position.Y));
            return (
                string.Join(' ', rooms.Select(room => $"{room.Use}{room.Area.Position - corner}{room.Area.Size}")),
                string.Join(' ', floor.Furnishings.Where(piece => rooms.Any(room => room.Area.HasPoint(piece.Cell))).Select(piece => $"{piece.Kind}{piece.Cell - corner}")));
        }
    }

    [Test]
    public void NothingTurnsItsFrontToARightHandWall()
    {
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        List<string> wrong = [];
        foreach (SiteType type in rig.Get<ISiteCatalog>().All.Concat(rig.Get<ISiteCatalog>().Metropolis).Where(type => !type.Outdoor && type.Kind != SiteKind.Tent))
        {
            foreach (int sanctum in type.Kind == SiteKind.Headquarters ? new[] { 3, 4, 5, 6 } : [2])
            {
                // Homes differ, so a few of each are looked at: ten is every way of dividing a room to let.
                foreach (int home in Enumerable.Range(0, type.Residents > 0 ? 10 : 1))
                {
                    wrong.AddRange(planner.Plan(type, sanctum, home: home, upgrades: type.Kind == SiteKind.Headquarters ? Enum.GetValues<Upgrade>() : null).Floors.SelectMany(floor => floor.Furnishings
                        // Turned pieces face right, so only the left-hand side of a room has its back to them.
                        .Where(piece => piece.Turned && piece.Kind.Fronted && piece.Kind != FurnitureKind.Chair)
                        .Where(piece => piece.Cell.X + piece.Size.X == floor.Rooms[floor.RoomAt(piece.Cell)].Area.End.X)
                        .Select(piece => $"{type.Kind} {piece.Kind} at {piece.Cell}")));
                }
            }
        }

        wrong.Take(20).ShouldBeEmpty(string.Join("; ", wrong.Take(20)));
    }

    [Test]
    public void EveryTenantHasARoomAndTheCultItsOwn()
    {
        IInteriors interiors = rig.Get<IInteriors>();
        Site apartments = rig.Session.Town.Sites.First(site => site.Kind == SiteKind.Apartments);
        List<int> residents = [.. rig.State.People.Where(person => person.Home == apartments.Id && !person.IsProphet).Select(person => person.Id)];

        BuildingPlan before = interiors.Plan(apartments.Id);
        before.Floors.Count.ShouldBe(4);
        before.Seat.ShouldBeFalse();
        // A flat's bedroom is shared by two.
        residents.GroupBy(id => before.Lodgings[id]).ShouldAllBe(room => room.Count() <= 2);
        before.Lodgings.Count.ShouldBe(residents.Count);

        rig.State.Cult.SanctumLevel = 2;
        BuildingPlan after = interiors.Plan(apartments.Id);
        after.Seat.ShouldBeTrue();
        after.At(after.Heart).Use.ShouldBe(RoomUse.Shrine);
        after.Lodgings[0].ShouldBe(after.Heart);
        // Nobody is turned out of their room, nor moved, to make way.
        residents.ShouldAllBe(id => after.Lodgings[id] == before.Lodgings[id] && after.Lodgings[id] != after.Heart);
    }

    [Test]
    public void ACoupleSharesADoubleBedAndStrangersDoNotWhileThereAreOtherBeds()
    {
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        SiteType house = rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.House1);

        BuildingPlan plan = planner.Plan(house, 0, false, [1, 2, 3, 4], new Dictionary<int, int> { [3] = 4, [4] = 3 });

        plan.Lodgings[3].ShouldBe(plan.Lodgings[4]);
        plan.Lodgings[1].ShouldNotBe(plan.Lodgings[3]);
        plan.Lodgings[2].ShouldNotBe(plan.Lodgings[3]);
        FloorPlan floor = plan.Floors[plan.Lodgings[3].Floor];
        floor.Furnishings.ShouldContain(piece => piece.Kind == FurnitureKind.DoubleBed && floor.RoomAt(piece.Cell + new Vector2(0.5f, 0.5f)) == plan.Lodgings[3].Room);

        IRoomStage stage = rig.Get<IRoomStage>();
        List<Person> couple = [rig.State.People[3], rig.State.People[4]];
        couple.ForEach(person => person.Activity = Activity.Sleeping);
        stage.Open(plan);
        stage.Update(couple, 0);
        stage.Actors.ShouldAllBe(actor => actor.Lying);
        // Side by side, a cell apart.
        stage.Actors.First().Position.DistanceTo(stage.Actors.Last().Position).ShouldBe(1, 0.01f);
    }

    [Test]
    public void AFlatIsSeveralRoomsOfItsTenantsOwn()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        Site apartments = rig.Session.Town.Sites.First(site => site.Kind == SiteKind.Apartments);
        BuildingPlan plan = rig.Get<IInteriors>().Plan(apartments.Id);
        Person tenant = rig.State.People[plan.Lodgings.First(lodging => lodging.Key != 0).Key];
        RoomAddress bedroom = plan.Lodgings[tenant.Id];
        FloorPlan floor = plan.Floors[bedroom.Floor];
        int suite = plan.At(bedroom).Suite;
        floor.Rooms.Where(room => room.Suite == suite).Select(room => room.Use).ShouldBe([RoomUse.Living, RoomUse.Kitchen, RoomUse.Bedroom, RoomUse.Washroom]);
        floor.Rooms.Where(room => room.Suite == suite).ShouldAllBe(room => room.Private);

        tenant.Activity = Activity.AtHome;
        stage.Open(plan);
        stage.Update([tenant], 0);

        RoomActor actor = stage.Actors.Single();
        floor.Rooms[floor.RoomAt(actor.Position)].Suite.ShouldBe(suite);
        actor.Floor.ShouldBe(bedroom.Floor);
    }

    /// <summary>
    /// A meeting at the cult's house is held in it, so nobody, the prophet included, is drawn in the street and in the rooms at once.
    /// </summary>
    [Test]
    public void AMeetingAtHomeIsHeldIndoorsWithNobodyInTwoPlaces()
    {
        rig.Cult.ReputationLevel = 4;
        rig.Cult.SanctumLevel = 3;
        rig.Cult.Funds = 100;
        rig.Cult.Supplies = 20;
        rig.State.Minutes = 18 * 60;
        rig.State.NextHappening = 1e12;
        foreach (Person student in rig.State.People.Where(person => person.Role == Role.Student).Take(2).ToList())
        {
            rig.Get<IFlock>().Join(student);
        }

        Person guest = rig.State.People.First(person => person.Role == Role.Retiree);
        guest.Known = true;
        guest.Confidence = 20;
        guest.Activity = Activity.Relaxing;
        Site home = rig.Get<IHeadquarters>().Base;
        List<int> team = [0, .. rig.State.Followers.Select(person => person.Id)];
        rig.Get<IMissionBoard>().Launch(MissionKind.Meeting, home.Id, team).ShouldBeNull();
        ICrowds crowds = rig.Get<ICrowds>();
        IInteriors interiors = rig.Get<IInteriors>();
        List<Person> gathered = [.. team.Select(id => rig.State.People[id])];

        bool held = false;
        for (int minute = 0; minute < 300 && !held; minute++)
        {
            rig.Run(1);
            held = gathered.All(person => person.At == home.Id && !person.IsMoving) && rig.State.Missions.Count > 0;
        }

        held.ShouldBeTrue();
        foreach (Person person in gathered)
        {
            interiors.Containing(person).ShouldBe(home.Id);
            crowds.Visible(person).ShouldBeFalse();
        }

        rig.State.People.Where(person => crowds.Visible(person) && interiors.Containing(person) >= 0).ShouldBeEmpty();
    }

    /// <summary>
    /// A building is laid out once, perhaps in the background, and again only when what it depends on changes.
    /// </summary>
    [Test]
    public async Task AnInsideIsLaidOutOnceInTheBackgroundAndAgainOnlyWhenThingsChange()
    {
        rig.Cult.SanctumLevel = 3;
        IInteriors interiors = rig.Get<IInteriors>();
        Site home = rig.Session.Town.Base(3);
        interiors.Ready(home.Id).ShouldBeFalse();

        await interiors.Prepare(home.Id);

        interiors.Ready(home.Id).ShouldBeTrue();
        BuildingPlan plan = interiors.Plan(home.Id);
        interiors.Plan(home.Id).ShouldBeSameAs(plan);

        rig.Cult.Upgrades.Add(Upgrade.Pantry);

        interiors.Ready(home.Id).ShouldBeFalse();
        interiors.Plan(home.Id).ShouldNotBeSameAs(plan);
    }

    [Test]
    public void GoingHomeOpensTheCultsOwnRoom()
    {
        IViewpoint viewpoint = rig.Get<IViewpoint>();
        IInteriors interiors = rig.Get<IInteriors>();
        // A bench in the park has no inside to go to.
        viewpoint.Home().ShouldBeFalse();
        viewpoint.Inside.ShouldBe(-1);

        foreach (int sanctum in new[] { 1, 2, 3 })
        {
            rig.State.Cult.SanctumLevel = sanctum;
            viewpoint.Home().ShouldBeTrue();
            viewpoint.Inside.ShouldBe(rig.Session.Town.Base(sanctum).Id);
            viewpoint.Floor.ShouldBe(interiors.Plan(viewpoint.Inside).Heart.Floor);
            viewpoint.Following.ShouldBe(-1);
        }

        rig.State.Cult.SanctumLevel = 2;
        viewpoint.Home();
        viewpoint.Floor.ShouldBe(1);
        viewpoint.Floors.ShouldBe(4);
        Arrive(rig.State.Prophet, viewpoint.Inside);
        viewpoint.Follow(0);
        viewpoint.Climb(9).ShouldBeTrue();
        viewpoint.Floor.ShouldBe(3);
        viewpoint.Following.ShouldBe(-1);
        viewpoint.Climb(1).ShouldBeFalse();
    }

    [Test]
    public void TenantsGoUpTheStairsToTheirOwnRoomsAndBackDown()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        Site apartments = rig.Session.Town.Sites.First(site => site.Kind == SiteKind.Apartments);
        BuildingPlan plan = rig.Get<IInteriors>().Plan(apartments.Id);
        Person tenant = rig.State.People[plan.Lodgings.First(lodging => lodging.Value.Floor == 2).Key];
        tenant.Activity = Activity.Sleeping;

        stage.Open(plan);
        stage.Update([], 0);
        stage.Update([tenant], 0);
        RoomActor actor = stage.Actors.Single();
        actor.Floor.ShouldBe(0);
        stage.Update([tenant], 60);
        actor.Floor.ShouldBe(2);
        plan.Floors[2].RoomAt(actor.Position).ShouldBe(plan.Lodgings[tenant.Id].Room);
        actor.Lying.ShouldBeTrue();

        // A hair's breadth still to go is gone, not stuck at for ever.
        actor.Path.Enqueue((actor.Floor, actor.Position + new Vector2(0.0005f, 0)));
        stage.Update([tenant], 1);
        actor.Walking.ShouldBeFalse();

        stage.Update([], 1);
        actor.Floor.ShouldBe(2);
        stage.Update([], 60);
        stage.Actors.ShouldBeEmpty();
    }

    [Test]
    public void OnlyBuildingsStandingCanBeLookedInto()
    {
        IInteriors interiors = rig.Get<IInteriors>();
        Site diner = rig.Session.Town.Sites.First(site => site.Kind == SiteKind.Diner);
        Site park = rig.Session.Town.Sites.First(site => site.Kind == SiteKind.Park);
        Site home = rig.Session.Town.Sites.First(site => site.Kind == SiteKind.Headquarters);

        interiors.Enterable(diner.Id).ShouldBeTrue();
        interiors.Enterable(park.Id).ShouldBeFalse();
        interiors.Enterable(-1).ShouldBeFalse();
        interiors.Enterable(home.Id).ShouldBeFalse();
        rig.State.Cult.SanctumLevel = 3;
        interiors.Enterable(home.Id).ShouldBeTrue();
    }

    [Test]
    public void FollowingSomebodyGoesInAndOutWithThem()
    {
        IViewpoint viewpoint = rig.Get<IViewpoint>();
        Site diner = rig.Session.Town.Sites.First(site => site.Kind == SiteKind.Diner);
        Person prophet = rig.State.People[0];
        Arrive(prophet, -1);

        viewpoint.Follow(prophet.Id);
        viewpoint.Inside.ShouldBe(-1);

        Arrive(prophet, diner.Id);
        viewpoint.Update();
        viewpoint.Inside.ShouldBe(diner.Id);
        viewpoint.Arriving.ShouldBe(prophet.Id);

        prophet.Path.Enqueue(diner.Entrance.Center);
        viewpoint.Update();
        viewpoint.Inside.ShouldBe(-1);
        viewpoint.Following.ShouldBe(prophet.Id);

        // Found already indoors, they have not just arrived.
        Arrive(prophet, diner.Id);
        viewpoint.Follow(prophet.Id);
        viewpoint.Inside.ShouldBe(diner.Id);
        viewpoint.Arriving.ShouldBe(-1);
    }

    [Test]
    public void LookingForYourselfStaysPutUntilYouLeave()
    {
        IViewpoint viewpoint = rig.Get<IViewpoint>();
        Site diner = rig.Session.Town.Sites.First(site => site.Kind == SiteKind.Diner);
        Person prophet = rig.State.People[0];
        Arrive(prophet, diner.Id);

        viewpoint.Follow(prophet.Id);
        viewpoint.Release();
        Arrive(prophet, -1);
        viewpoint.Update();
        viewpoint.Inside.ShouldBe(diner.Id);

        viewpoint.Follow(prophet.Id);
        Arrive(prophet, diner.Id);
        viewpoint.Update();
        viewpoint.Leave();
        viewpoint.Update();
        viewpoint.Inside.ShouldBe(-1);
        viewpoint.Following.ShouldBe(-1);

        viewpoint.Enter(diner.Id).ShouldBeTrue();
        viewpoint.Update();
        viewpoint.Inside.ShouldBe(diner.Id);
    }

    [Test]
    public void ThoseInsideAreSettledAndLaterComersAndGoersWalk()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        BuildingPlan plan = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.Diner), 0);
        Person cook = rig.State.People[1];
        Person diner = rig.State.People[2];
        cook.Activity = Activity.Working;
        diner.Activity = Activity.Eating;

        stage.Open(plan);
        stage.Update([cook], 0);
        RoomActor behind = stage.Actors.Single();
        behind.Walking.ShouldBeFalse();
        behind.Spot!.Use.ShouldBe(SpotUse.Work);

        stage.Update([cook, diner], 0);
        RoomActor guest = stage.Actors.Single(actor => actor.Person == diner.Id);
        guest.Position.ShouldBe(plan.Doorstep);
        stage.Update([cook, diner], 60);
        guest.Position.ShouldBe(guest.Spot!.Position);
        guest.Spot.Use.ShouldBe(SpotUse.Seat);

        stage.Update([cook], 0.1);
        guest.Leaving.ShouldBeTrue();
        stage.Update([cook], 60);
        stage.Actors.Single().Person.ShouldBe(cook.Id);
    }

    [Test]
    public void WhoeverComesToHoldRitesStandsBeforeTheOtherAndTheyFaceEachOther()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        BuildingPlan plan = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.House1), 0, false, [1]);
        Person host = rig.State.People[1];
        Person caller = rig.State.People[0];
        host.Activity = Activity.Sleeping;
        caller.Activity = Activity.Mission;
        caller.Doing = DutyKind.Rite;
        (caller.Partner, host.Partner) = (host.Id, caller.Id);

        stage.Open(plan);
        stage.Update([host, caller], 0);
        stage.Update([host, caller], 60);

        RoomActor there = stage.Actors.Single(actor => actor.Person == host.Id);
        RoomActor come = stage.Actors.Single(actor => actor.Person == caller.Id);
        // Nobody is left lying in bed while somebody speaks to them.
        there.Spot!.Use.ShouldNotBe(SpotUse.Bed);
        come.Position.DistanceTo(there.Position).ShouldBeLessThan(1.1f);
        come.Facing.ShouldBe((there.Position - come.Position).ToFacing());
        there.Facing.ShouldBe((come.Position - there.Position).ToFacing());
    }

    [Test]
    public void MostOfThoseOutAtTheClubDance()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        BuildingPlan plan = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.Nightclub), 0);
        List<Person> revellers = [.. rig.State.People.Skip(1).Take(8)];
        revellers.ForEach(person => person.Activity = Activity.Drinking);

        stage.Open(plan);
        stage.Update(revellers, 0);

        stage.Actors.Count(actor => actor.Pose == Pose.Dance && !actor.Seated).ShouldBe(6);
        stage.Actors.Count(actor => actor.Seated).ShouldBe(2);
    }

    [Test]
    public void CallersWaitInTheWaitingRoom()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        BuildingPlan plan = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.Clinic), 0);
        List<Person> callers = [.. rig.State.People.Skip(1).Take(8)];
        callers.ForEach(person => person.Activity = Activity.Visiting);

        stage.Open(plan);
        stage.Update(callers, 0);

        stage.Actors.ShouldAllBe(actor => plan.Floors[actor.Floor].Rooms[plan.Floors[actor.Floor].RoomAt(actor.Position)].Use == RoomUse.Waiting);
    }

    [Test]
    public void ThoseWhoMeetOverCoffeeSitAtOneTable()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        BuildingPlan plan = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.Diner), 0);
        Person guest = rig.State.People[1];
        Person host = rig.State.People[0];
        guest.Activity = Activity.Drinking;
        host.Activity = Activity.Mission;
        host.Doing = DutyKind.Befriend;
        (host.Partner, guest.Partner) = (guest.Id, host.Id);

        stage.Open(plan);
        stage.Update([guest, host], 0);
        stage.Update([guest, host], 60);

        stage.Actors.ShouldAllBe(actor => actor.Seated && actor.Spot!.AtTable);
        stage.Actors.First().Position.DistanceTo(stage.Actors.Last().Position).ShouldBeLessThan(1.5f);
    }

    [Test]
    public void VisitorsWithNowhereToSitStayOutOfTheLockup()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        BuildingPlan plan = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.PoliceStation), 0);
        List<Person> crowd = [.. rig.State.People.Skip(1).Take(30)];
        foreach (Person person in crowd)
        {
            person.Activity = Activity.Waiting;
        }

        stage.Open(plan);
        stage.Update(crowd, 0);

        stage.Actors.ShouldAllBe(actor => Reaches(plan, actor.Floor, actor.Position));
        stage.Actors.ShouldAllBe(actor => plan.Floors[actor.Floor].Rooms[plan.Floors[actor.Floor].RoomAt(actor.Position)].Use != RoomUse.Cells);
    }

    private IEnumerable<string> Faults(BuildingPlan plan, List<int> lodgers)
    {
        if (!plan.Floors[0].Free(plan.DoorCell))
        {
            yield return "the door is blocked";
        }

        if (plan.Lodgings.Count != lodgers.Count + (plan.Seat ? 1 : 0))
        {
            yield return $"{plan.Lodgings.Count} lodgings for {lodgers.Count} lodgers";
        }

        foreach (IGrouping<RoomAddress, int> shared in lodgers.Where(plan.Lodgings.ContainsKey).GroupBy(person => plan.Lodgings[person]))
        {
            int beds = plan.Floors[shared.Key.Floor].Spots.Count(spot => spot.Use == SpotUse.Bed && plan.Floors[shared.Key.Floor].RoomAt(spot.Position) == shared.Key.Room);
            if (beds < shared.Count())
            {
                yield return $"{beds} beds for {shared.Count()} in {shared.Key}";
            }
        }

        for (int level = 0; level < plan.Floors.Count; level++)
        {
            FloorPlan floor = plan.Floors[level];
            List<Vector2I> cells = [.. Enumerable.Range(0, floor.Width * floor.Depth).Select(index => new Vector2I(index % floor.Width, index / floor.Width))];
            if (cells.Any(cell => floor.Rooms.Count(room => room.Area.HasPoint(cell)) != 1))
            {
                yield return $"floor {level} is not shared out exactly";
            }

            List<Vector2I> covered = [.. floor.Furnishings.Where(piece => !piece.Kind.Flat).SelectMany(Cells)];
            foreach (Vector2I cell in covered.Where(cell => !floor.Has(cell)))
            {
                yield return $"floor {level} has furniture outside at {cell}";
            }

            foreach (IGrouping<Vector2I, Vector2I> cell in covered.GroupBy(cell => cell).Where(group => group.Count() > 1))
            {
                yield return $"floor {level} has furniture overlapping at {cell.Key}";
            }

            // The lockup is the one place nobody can walk out of.
            foreach (Spot spot in floor.Spots.Where(spot => spot.Use != SpotUse.Cell && (spot.Floor != level || !Reaches(plan, level, spot.Position))))
            {
                yield return $"floor {level} {spot.Use} cut off at {spot.Position}";
            }

            for (int index = 0; index < floor.Rooms.Count; index++)
            {
                Room room = floor.Rooms[index];
                if (room.Use != RoomUse.Cells && !cells.Any(cell => floor.RoomAt(cell) == index && floor.Free(cell) && Reaches(plan, level, cell + new Vector2(0.5f, 0.5f))))
                {
                    yield return $"floor {level} {room.Use} at {room.Area.Position} cannot be entered";
                }
            }

            if (level < plan.Floors.Count - 1 && !Reaches(plan, level, plan.FootOfStairs))
            {
                yield return $"floor {level} cannot reach the stairs up";
            }
        }

        static IEnumerable<Vector2I> Cells(Furnishing piece)
            => Enumerable.Range(0, piece.Size.X * piece.Size.Y).Select(index => piece.Cell + new Vector2I(index % piece.Size.X, index / piece.Size.X));
    }

    // From the street door downstairs, and from the head of the stairs above.
    private bool Reaches(BuildingPlan plan, int level, Vector2 position)
        => rig.Get<IRoomRoutes>().Find(plan.Floors[level], level == 0 ? plan.Doorstep : plan.HeadOfStairs, position) is not null;

    private void Arrive(Person person, int site)
    {
        person.Path.Clear();
        person.At = site;
        person.Activity = Activity.Relaxing;
    }
}
