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
    public void EveryBuildingHasARoomThatCanBeWalked()
    {
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        IRoomRoutes routes = rig.Get<IRoomRoutes>();
        // Everything wrong with every kind is gathered, to be put right at once.
        List<string> wrong = [];
        foreach (SiteType type in rig.Get<ISiteCatalog>().All.Where(type => !type.Outdoor))
        {
            RoomPlan room = planner.Plan(type, 6);
            List<Vector2I> covered = [.. room.Furnishings.Where(piece => !piece.Kind.Flat).SelectMany(Cells)];
            wrong.AddRange(covered.Where(cell => cell.X < 0 || cell.Y < 0 || cell.X >= room.Width || cell.Y >= room.Depth).Select(cell => $"{type.Kind} furniture outside at {cell}"));
            wrong.AddRange(covered.GroupBy(cell => cell).Where(group => group.Count() > 1).Select(group => $"{type.Kind} furniture overlaps at {group.Key}"));
            wrong.AddRange(room.Spots.Where(spot => !new Rect2(0, 0, room.Width, room.Depth).HasPoint(spot.Position)).Select(spot => $"{type.Kind} {spot.Use} outside at {spot.Position}"));
            // The lockup is the one place nobody can walk out of.
            wrong.AddRange(room.Spots.Where(spot => spot.Use != SpotUse.Cell && routes.Find(room, room.Doorstep, spot.Position) is null).Select(spot => $"{type.Kind} {spot.Use} cut off at {spot.Position}"));
            if (!room.Free(room.DoorCell) || room.Spots.Count == 0)
            {
                wrong.Add($"{type.Kind} has a blocked door or nowhere to be");
            }
        }

        wrong.ShouldBeEmpty(string.Join("; ", wrong));

        static IEnumerable<Vector2I> Cells(Furnishing piece)
            => Enumerable.Range(0, piece.Size.X * piece.Size.Y).Select(index => piece.Cell + new Vector2I(index % piece.Size.X, index / piece.Size.X));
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
        RoomPlan room = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.Diner), 0);
        Person cook = rig.State.People[1];
        Person diner = rig.State.People[2];
        cook.Activity = Activity.Working;
        diner.Activity = Activity.Eating;

        stage.Open(room);
        stage.Update([cook], 0);
        RoomActor behind = stage.Actors.Single();
        behind.Walking.ShouldBeFalse();
        behind.Spot!.Use.ShouldBe(SpotUse.Work);

        stage.Update([cook, diner], 0);
        RoomActor guest = stage.Actors.Single(actor => actor.Person == diner.Id);
        guest.Position.ShouldBe(room.Doorstep);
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
        RoomPlan room = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.House1), 0);
        Person host = rig.State.People[1];
        Person caller = rig.State.People[0];
        host.Activity = Activity.Sleeping;
        caller.Activity = Activity.Mission;
        caller.Doing = DutyKind.Rite;
        (caller.Partner, host.Partner) = (host.Id, caller.Id);

        stage.Open(room);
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
    public void ThoseWhoMeetOverCoffeeSitAtOneTable()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        RoomPlan room = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.Diner), 0);
        Person guest = rig.State.People[1];
        Person host = rig.State.People[0];
        guest.Activity = Activity.Drinking;
        host.Activity = Activity.Mission;
        host.Doing = DutyKind.Befriend;
        (host.Partner, guest.Partner) = (guest.Id, host.Id);

        stage.Open(room);
        stage.Update([guest, host], 0);
        stage.Update([guest, host], 60);

        stage.Actors.ShouldAllBe(actor => actor.Seated && actor.Spot!.AtTable);
        stage.Actors.First().Position.DistanceTo(stage.Actors.Last().Position).ShouldBeLessThan(1.5f);
    }

    [Test]
    public void VisitorsWithNowhereToSitStayOutOfTheLockup()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        RoomPlan room = rig.Get<IInteriorPlanner>().Plan(rig.Get<ISiteCatalog>().All.First(type => type.Kind == SiteKind.PoliceStation), 0);
        List<Person> crowd = [.. rig.State.People.Skip(1).Take(30)];
        foreach (Person person in crowd)
        {
            person.Activity = Activity.Waiting;
        }

        stage.Open(room);
        stage.Update(crowd, 0);

        IRoomRoutes routes = rig.Get<IRoomRoutes>();
        stage.Actors.ShouldAllBe(actor => routes.Find(room, room.Doorstep, actor.Position) != null);
    }

    private void Arrive(Person person, int site)
    {
        person.Path.Clear();
        person.At = site;
        person.Activity = Activity.Relaxing;
    }
}
