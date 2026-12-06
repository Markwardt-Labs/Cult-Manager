namespace Markwardt.CultManager;

internal sealed class RepeatTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IMissionBoard board = null!;
    private List<Person> followers = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        board = rig.Get<IMissionBoard>();
        rig.Cult.ReputationLevel = 6;
        rig.Cult.SanctumLevel = 3;
        rig.Cult.Funds = 100;
        rig.Cult.Supplies = 20;
        followers = [.. rig.State.People.Where(person => person.Role == Role.Drifter || person.Role == Role.Student).Take(4)];
        foreach (Person person in followers)
        {
            rig.Get<IFlock>().Join(person);
        }
    }

    [Test]
    public void WhatWasNeverPlannedCannotBeSentAgain()
    {
        board.Next(MissionKind.Burglary).ShouldBeNull();
        board.RepeatRefusal(MissionKind.Burglary).ShouldNotBeNull();
        board.Repeat(MissionKind.Burglary).ShouldNotBeNull();
        rig.State.Missions.ShouldBeEmpty();
    }

    [Test]
    public void TheSamePeopleGoToTheSamePlace()
    {
        Outing sent = Planned();

        board.Repeat(MissionKind.Burglary).ShouldBeNull();

        Mission again = rig.State.Missions.Single();
        again.Site.ShouldBe(sent.Site);
        again.Members.ShouldBe(sent.Members);
    }

    [Test]
    public void SomebodyElseGoesForThoseWhoCannot()
    {
        Outing sent = Planned();
        rig.State.People[sent.Members[0]].JailedUntil = rig.State.Minutes + 600;

        Outing next = board.Next(MissionKind.Burglary)!;

        next.Members.Count.ShouldBe(sent.Members.Count);
        next.Members.ShouldNotContain(sent.Members[0]);
        next.Members.ShouldContain(sent.Members[1]);
        board.RepeatRefusal(MissionKind.Burglary).ShouldBeNull();
    }

    [Test]
    public void AStandInDoesNotTakeAnybodysPlaceForGood()
    {
        List<int> team = [followers[0].Id, followers[1].Id, followers[2].Id];
        board.Launch(MissionKind.Burglary, rig.Session.Town.First(SiteKind.House1).Id, team).ShouldBeNull();
        board.Recall(rig.State.Missions.Single());
        followers[2].JailedUntil = rig.State.Minutes + 600;

        board.Repeat(MissionKind.Burglary).ShouldBeNull();

        rig.State.Missions.Single().Members.ShouldBe([followers[0].Id, followers[1].Id, followers[3].Id], ignoreOrder: true);
        rig.State.Outings[MissionKind.Burglary].Members.ShouldBe(team);
        board.Recall(rig.State.Missions.Single());
        followers[2].JailedUntil = 0;
        board.Next(MissionKind.Burglary)!.Members.ShouldBe(team);
    }

    [Test]
    public void APlanMadeAtHomeFollowsTheCultWhenItMoves()
    {
        rig.Cult.ReputationLevel = 9;
        rig.Cult.DarkLevel = 1;
        rig.Cult.Supplies = 20;
        rig.State.Minutes = 22 * 60;
        rig.Cult.SanctumLevel = 2;
        int old = rig.Session.Town.Base(rig.Cult.SanctumLevel).Id;
        board.Launch(MissionKind.MidnightRite, old, [0, followers[0].Id, followers[1].Id]).ShouldBeNull();
        board.Recall(rig.State.Missions.Single());

        rig.Cult.SanctumLevel = 3;

        int home = rig.Session.Town.Base(rig.Cult.SanctumLevel).Id;
        home.ShouldNotBe(old);
        board.Next(MissionKind.MidnightRite)!.Site.ShouldBe(home);
    }

    [Test]
    public void WhatCannotBePaidForIsRefused()
    {
        rig.State.Minutes = 18 * 60;
        Person acquaintance = rig.State.People.First(person => !person.IsFollower && person.Role == Role.Retiree);
        acquaintance.Known = true;
        acquaintance.Activity = Activity.Waiting;
        board.Launch(MissionKind.Meeting, rig.Get<IHeadquarters>().Base.Id, [0, followers[0].Id, followers[1].Id]).ShouldBeNull();
        board.Recall(rig.State.Missions.Single());
        rig.Cult.Supplies = 0;

        board.RepeatRefusal(MissionKind.Meeting).ShouldNotBeNull();
        board.Repeat(MissionKind.Meeting);

        rig.State.Missions.ShouldBeEmpty();
    }

    [Test]
    public void DirectOrdersAreNotRemembered()
    {
        rig.State.Minutes = 18 * 60;

        board.Order(MissionKind.Collection).ShouldBeNull();

        rig.State.Outings.ShouldBeEmpty();
    }

    [Test]
    public async Task ThePlanIsKeptInTheSavedGame()
    {
        Outing sent = Planned();

        await rig.Get<ISaveStore>().Write(rig.State);
        GameState read = (await rig.Get<ISaveStore>().Read())!;

        read.Outings[MissionKind.Burglary].Site.ShouldBe(sent.Site);
        read.Outings[MissionKind.Burglary].Members.ShouldBe(sent.Members);
        Directory.Delete(rig.Get<SaveOptions>().Folder, true);
    }

    // Sent out once and called straight back, so that everybody is free again.
    private Outing Planned()
    {
        List<int> team = [followers[0].Id, followers[1].Id];
        board.Launch(MissionKind.Burglary, rig.Session.Town.First(SiteKind.House1).Id, team).ShouldBeNull();
        board.Recall(rig.State.Missions.Single());
        return rig.State.Outings[MissionKind.Burglary];
    }
}
