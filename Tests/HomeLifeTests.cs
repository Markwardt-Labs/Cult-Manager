namespace Markwardt.CultManager;

/// <summary>
/// Tests for the faithful living and holding their ceremonies under the cult's roof.
/// </summary>
internal sealed class HomeLifeTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private List<Person> followers = null!;

    /// <summary>
    /// Sets up a cult of a few with a house of its own.
    /// </summary>
    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        rig.Cult.ReputationLevel = 9;
        rig.Cult.SanctumLevel = 3;
        followers = [.. rig.State.People.Where(person => person.Role == Role.Drifter || person.Role == Role.Student).Take(3)];
        foreach (Person person in followers)
        {
            rig.Get<IFlock>().Join(person);
        }
    }

    /// <summary>
    /// Away from their jobs they are at home, indoors or out in front of it.
    /// </summary>
    [Test]
    public void TheFaithfulSleepAndSpendTheirOwnTimeAtHome()
    {
        int home = Home();
        List<ScheduleStep> away = [.. Week(followers[0]).Where(at => rig.Get<ITimetable>().At(followers[0], at.Minutes).Block != TimeBlock.Work).Select(at => at.Step)];

        away.ShouldAllBe(step => step.Site == home);
        away.ShouldContain(step => step.Activity == Activity.Sleeping && !step.Outside);
        away.ShouldContain(step => step.Activity == Activity.Chores && step.Outside);
        away.ShouldContain(step => step.Activity == Activity.Praying);
    }

    /// <summary>
    /// A park bench is no home to bring anybody to.
    /// </summary>
    [Test]
    public void WithoutARoofTheySleepAtTheirOwn()
    {
        rig.Cult.SanctumLevel = 0;

        Week(followers[0]).Where(at => at.Step.Activity == Activity.Sleeping).ShouldAllBe(at => at.Step.Site == followers[0].Home);
    }

    /// <summary>
    /// Chores out front are done in view, and going back in takes them out of it.
    /// </summary>
    [Test]
    public void SomebodyBusyOutFrontIsSeenThere()
    {
        Person follower = followers[0];
        Site home = rig.Session.Town.Sites[Home()];
        rig.State.Minutes = Week(follower).First(at => at.Step is { Outside: true, Activity: Activity.Chores }).Minutes;
        ITownLife life = rig.Get<ITownLife>();

        Settle(life, follower);

        rig.Get<ICrowds>().Visible(follower).ShouldBeTrue();
        rig.Get<IInteriors>().Containing(follower).ShouldBe(-1);
        follower.Position.Y.ShouldBeGreaterThan(home.Origin.Y + home.Type.Depth - 1);
        follower.Pose.ShouldBeOneOf(Pose.Sweep, Pose.Search, Pose.Hammer);

        rig.State.Minutes = Week(follower).First(at => at.Step.Activity == Activity.Sleeping).Minutes;
        Settle(life, follower);

        rig.Get<IInteriors>().Containing(follower).ShouldBe(home.Id);
    }

    /// <summary>
    /// A rented room holds no bunks for them, so they lie on the floor of it, and guests crowd in with them.
    /// </summary>
    [Test]
    public void WhoeverHasNoBedLiesOnABedroll()
    {
        rig.Cult.SanctumLevel = 1;
        int home = Home();
        IInteriors interiors = rig.Get<IInteriors>();
        foreach (Person follower in followers)
        {
            (follower.At, follower.Activity) = (home, Activity.Sleeping);
            follower.Path.Clear();
        }

        Person guest = rig.State.People.First(person => !person.IsFollower && person.Role == Role.Retiree && person.Home != home);
        (guest.At, guest.Activity) = (home, Activity.Gathering);
        guest.Path.Clear();
        BuildingPlan plan = interiors.Plan(home);
        IRoomStage stage = rig.Get<IRoomStage>();

        stage.Open(plan);
        stage.Update([.. followers, guest], 0);

        List<RoomActor> sleepers = [.. stage.Actors.Where(actor => actor.Person != guest.Id)];
        sleepers.ShouldAllBe(actor => actor.Lying);
        sleepers.Select(actor => (actor.Floor, actor.Position)).Distinct().Count().ShouldBe(followers.Count);
        RoomActor visitor = stage.Actors.Single(actor => actor.Person == guest.Id);
        new RoomAddress(visitor.Floor, plan.Floors[visitor.Floor].RoomAt(visitor.Position)).ShouldBe(plan.Heart);
    }

    /// <summary>
    /// What can be held under the cult's roof is held in public only while it has none.
    /// </summary>
    [Test]
    public void RitualsLeaveThePublicOnceThereIsAHome()
    {
        IMissionCatalog catalog = rig.Get<IMissionCatalog>();
        Site cemetery = rig.Session.Town.First(SiteKind.Cemetery);
        Site square = rig.Session.Town.First(SiteKind.TownSquare);
        Site home = rig.Session.Town.Sites[Home()];
        Site bench = rig.Session.Town.Base(0);

        foreach ((MissionKind kind, Site open) in new[] { (MissionKind.MidnightRite, cemetery), (MissionKind.FinalRite, square) })
        {
            MissionDefinition mission = catalog.Get(kind);
            mission.Fits(home, home).ShouldBeTrue();
            mission.Fits(open, home).ShouldBeFalse();
            mission.Fits(open, bench).ShouldBeTrue();
        }

        catalog.Get(MissionKind.Rally).Fits(square, home).ShouldBeTrue();
    }

    /// <summary>
    /// A place is dressed for whatever is weightiest there.
    /// </summary>
    [Test]
    public void WhatIsBeingHeldIsToldByPlace()
    {
        int home = Home();
        ICeremonies ceremonies = rig.Get<ICeremonies>();
        ceremonies.Current().ShouldBeEmpty();

        (followers[0].At, followers[0].Activity) = (home, Activity.Gathering);
        followers[0].Path.Clear();
        ceremonies.Current()[home].ShouldBe(Ceremony.Gathering);

        rig.State.Missions.Add(new() { Id = 1, Kind = MissionKind.Vigil, Site = home, Phase = MissionPhase.Working });
        ceremonies.Current()[home].ShouldBe(Ceremony.Rite);
    }

    private int Home()
        => rig.Session.Town.Base(rig.Cult.SanctumLevel).Id;

    private IEnumerable<(double Minutes, ScheduleStep Step)> Week(Person person)
    {
        IRoutine routine = rig.Get<IRoutine>();
        int home = Home();
        return Enumerable.Range(0, 7 * 48).Select(half => (half * 30.0, routine.Next(person, rig.Session.Town, half * 30, home, Sky.Clear))).ToList();
    }

    // Sets them off and walks them the whole way. An hour at once lets everybody whose plans changed set out.
    private void Settle(ITownLife life, Person person)
    {
        life.Update(60);
        life.Step(person, 1000);
        life.Update(60);
    }
}
