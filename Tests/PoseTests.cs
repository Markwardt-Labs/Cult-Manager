namespace Markwardt.CultManager;

internal sealed class PoseTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        rig.State.Minutes = 12.5 * 60;
        rig.State.NextHappening = 1e12;
    }

    [Test]
    public void EveryPoseMovesAndTheSheetHasItsFrames()
    {
        using Image sheet = GD.Load<Texture2D>("res://Assets/Characters/People.png").GetImage();
        int width = Pose.Columns;
        // Outfits are drawn in three blocks of columns, side by side.
        sheet.GetWidth().ShouldBe(width * 12 * 3);

        foreach (Pose pose in Enum.GetValues<Pose>())
        {
            foreach (bool seated in new[] { false, true })
            {
                int[] columns = [.. Enumerable.Range(0, 200).Select(step => pose.Column(step * 0.1, 3, null, seated)).Distinct()];
                columns.ShouldAllBe(column => column >= 0 && column < width);

                // The first look, turned to the viewer.
                int pictures = columns.Select(column => Convert.ToHexString(sheet.GetRegion(new Rect2I(column * 12, 20, 12, 20)).GetData())).Distinct().Count();
                pictures.ShouldBeGreaterThan(1, $"{pose} {(seated ? "seated" : "standing")} holds still");
            }
        }
    }

    [Test]
    public void ThoseIndoorsAreSeenAtWhatTheyCameFor()
    {
        IRoomStage stage = rig.Get<IRoomStage>();
        IInteriorPlanner planner = rig.Get<IInteriorPlanner>();
        ISiteCatalog sites = rig.Get<ISiteCatalog>();
        Person worker = rig.State.People[1];
        Person guest = rig.State.People[2];
        worker.Activity = Activity.Working;
        guest.Activity = Activity.Eating;

        stage.Open(planner.Plan(sites.All.First(type => type.Kind == SiteKind.Diner), 0));
        stage.Update([worker, guest], 0);
        RoomActor eating = stage.Actors.Single(actor => actor.Person == guest.Id);
        eating.Seated.ShouldBeTrue();
        eating.Pose.ShouldBe(Pose.Eat);
        stage.Actors.Single(actor => actor.Person == worker.Id).Pose.ShouldNotBe(Pose.None);

        stage.Open(planner.Plan(sites.All.First(type => type.Kind == SiteKind.Newspaper), 0));
        stage.Update([worker], 0);
        stage.Actors.Single().Pose.ShouldBeOneOf(Pose.Type, Pose.Talk, Pose.Work);

        guest.Activity = Activity.Sleeping;
        stage.Open(planner.Plan(sites.All.First(type => type.Kind == SiteKind.House1), 0, false, [guest.Id]));
        stage.Update([guest], 0);
        stage.Actors.Single().Lying.ShouldBeTrue();
    }

    [Test]
    public void WhoeverStopsAtABenchSitsOnItOneToABench()
    {
        ISpots spots = rig.Get<ISpots>();

        rig.Run(90);

        List<Person> sitting = [.. rig.State.People.Where(person => person.Seated)];
        sitting.ShouldNotBeEmpty();
        sitting.ShouldAllBe(person => !person.IsMoving && person.Facing == Facing.SouthWest && spots.Seat(person.Position) == person.Position);
        sitting.Select(person => person.Position).ShouldBeUnique();
    }

    [Test]
    public void CoffeeBroughtAlongIsDrunkBetweenTheTalk()
    {
        IDuties duties = rig.Get<IDuties>();
        rig.Cult.ReputationLevel = 12;
        rig.Cult.Funds = 500;
        Person prophet = rig.State.Prophet;
        Person drifter = rig.State.People.First(person => person.Role == Role.Drifter);
        drifter.Known = true;
        Site park = rig.Session.Town.Base(0);
        prophet.Position = park.Entrance.Center;
        drifter.Position = park.Entrance.Center + new Vector2(2, 0);
        drifter.At = -1;
        drifter.Goal = park.Id;
        drifter.Path = new Queue<Vector2>([park.Entrance.Center + new Vector2(8, 0)]);
        duties.Assign(prophet, DutyKind.Befriend, drifter.Id, Approach.Coffee).ShouldBeNull();
        ISimulation simulation = rig.Get<ISimulation>();
        IGameClock clock = rig.Get<IGameClock>();
        HashSet<Pose> seen = [];

        for (int tick = 0; tick < 600 && !(seen.Contains(Pose.Talk) && seen.Contains(Pose.Drink)); tick++)
        {
            clock.Speed = clock.Fast;
            simulation.Tick(0.1);
            if (drifter.Partner == prophet.Id)
            {
                drifter.Pose.ShouldBe(prophet.Pose);
                seen.Add(prophet.Pose);
            }
        }

        seen.ShouldContain(Pose.Talk);
        seen.ShouldContain(Pose.Drink);
    }
}
