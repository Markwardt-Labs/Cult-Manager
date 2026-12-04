namespace Markwardt.CultManager;

internal sealed class DutyTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void ThereAreNoDutiesBeforeTheyAreLearned()
    {
        GameRig rig = new();
        rig.Cult.Stage = 8;
        Person follower = Follower(rig);

        rig.Get<IDuties>().Offered.ShouldBeEmpty();
        rig.Get<IDuties>().Assign(follower, MissionKind.Beg);

        follower.Duty.ShouldBeNull();
        rig.State.Missions.ShouldBeEmpty();
    }

    [Test]
    public void OnlyHarmlessWorkAlreadyLearnedIsOffered()
    {
        GameRig rig = Settled();
        MissionCatalog catalog = new();

        rig.Get<IDuties>().Offered.ShouldBe([MissionKind.Beg, MissionKind.Dig, MissionKind.OddJobs, MissionKind.Pamphlets, MissionKind.Print, MissionKind.DoorKnocking]);
        rig.Cult.Stage = 26;
        rig.Get<IDuties>().Offered.ShouldAllBe(kind => !catalog.Get(kind).Crime);
        rig.Get<IDuties>().Assign(Follower(rig), MissionKind.Shoplift);

        rig.State.Followers.ShouldAllBe(person => person.Duty == null);
    }

    [Test]
    public void ADutyIsTakenUpAtOnceByDayAndAgainAfterARest()
    {
        GameRig rig = Settled();
        Person follower = Follower(rig);

        rig.Get<IDuties>().Assign(follower, MissionKind.Beg);

        Mission mission = rig.State.Missions.ShouldHaveSingleItem();
        mission.Standing.ShouldBeTrue();
        mission.Members.ShouldBe([follower.Id]);

        rig.Run(10 * 60);

        rig.State.DutyTake.Errands.ShouldBeGreaterThanOrEqualTo(2);
        rig.State.DutyTake.Money.ShouldBeGreaterThan(0);
        follower.Duty.ShouldBe(MissionKind.Beg);
    }

    [Test]
    public void DutiesTeachAndStirNothingAndAreReportedTogetherInTheEvening()
    {
        GameRig rig = Settled();
        Person follower = Follower(rig);
        double loyalty = follower.Loyalty;
        int written = rig.State.Journal.Count;
        rig.Get<IDuties>().Assign(follower, MissionKind.Beg);

        rig.Run(6 * 60);

        follower.Loyalty.ShouldBe(loyalty);
        follower.Experience.ShouldBe(0);
        rig.State.Journal.Skip(written).ShouldNotContain(entry => entry.Text.StartsWith("Beg"));

        rig.Run((22 * 60) + 30 - rig.State.Clock);

        rig.State.Journal.ShouldContain(entry => entry.Text.StartsWith("The day's duties"));
        rig.State.DutyTake.Errands.ShouldBe(0);
    }

    [Test]
    public void NobodySetsOutOnADutyAtNight()
    {
        GameRig rig = Settled();
        rig.State.Minutes = 23 * 60;
        Person follower = Follower(rig);

        rig.Get<IDuties>().Assign(follower, MissionKind.Beg);

        rig.State.Missions.ShouldBeEmpty();
        rig.Get<IDuties>().Waiting(follower).ShouldBe("Resting until morning.");
        rig.Run((9 * 60) + 30);
        rig.State.Missions.ShouldContain(mission => mission.Standing);
    }

    [Test]
    public void SomebodyCalledBackStaysWithinReachForAWhile()
    {
        GameRig rig = Settled();
        Person follower = Follower(rig);
        rig.Get<IDuties>().Assign(follower, MissionKind.Beg);

        rig.Get<IMissionBoard>().Recall(rig.State.Missions[0]);
        rig.Get<IDuties>().Hour(9);

        rig.State.Missions.ShouldBeEmpty();
        rig.Get<IFlock>().Free(follower).ShouldBeTrue();
        rig.Get<IDuties>().Waiting(follower).ShouldBe("Resting a while.");
    }

    [Test]
    public void ErrandsGoFirstToThoseWithNoDuty()
    {
        GameRig rig = Settled();
        rig.State.Minutes = 23 * 60;
        Person bound = Follower(rig);
        Person idle = Follower(rig);
        rig.Get<IDuties>().Assign(bound, MissionKind.Beg);

        rig.Get<IMissionBoard>().Volunteer(MissionKind.Beg).ShouldBe(idle.Id);
    }

    [Test]
    public void PrintingKeepsTheRentBackAndStopsWhenThereIsPaperEnough()
    {
        GameRig rig = Settled();
        IDuties duties = rig.Get<IDuties>();
        Person follower = Follower(rig);
        rig.Cult.Money = 15;

        duties.Assign(follower, MissionKind.Print);

        rig.State.Missions.ShouldBeEmpty();
        duties.Waiting(follower).ShouldBe("The money is being kept for the rent.");

        rig.Cult.Money = 500;
        rig.Cult.Pamphlets = 60;
        duties.Waiting(follower).ShouldBe("There are pamphlets enough.");

        rig.Cult.Pamphlets = 0;
        duties.Hour(9);
        rig.State.Missions.ShouldHaveSingleItem().Kind.ShouldBe(MissionKind.Print);
    }

    [Test]
    public void EveryoneWithoutADutyCanBeGivenOneAndAllStoodDown()
    {
        GameRig rig = Settled();
        IDuties duties = rig.Get<IDuties>();
        Person first = Follower(rig);
        Person second = Follower(rig);
        duties.Assign(first, MissionKind.Dig);

        duties.AssignRest(MissionKind.Beg);

        first.Duty.ShouldBe(MissionKind.Dig);
        second.Duty.ShouldBe(MissionKind.Beg);
        rig.State.Prophet.Duty.ShouldBeNull();

        duties.StandDown();

        rig.State.People.ShouldAllBe(person => person.Duty == null);
    }

    [Test]
    public void LeavingTheCultEndsTheDuty()
    {
        GameRig rig = Settled();
        Person follower = Follower(rig);
        rig.Get<IDuties>().Assign(follower, MissionKind.Beg);

        rig.Get<IFlock>().Lose(follower, "Gone.");

        follower.Duty.ShouldBeNull();
    }

    [Test]
    public async Task DutiesAreKeptInTheSavedGame()
    {
        GameRig rig = Settled();
        Person follower = Follower(rig);
        rig.Get<IDuties>().Assign(follower, MissionKind.Beg);

        await rig.Get<ISaveStore>().Write(rig.State);
        GameState? read = await rig.Get<ISaveStore>().Read();

        read!.People[follower.Id].Duty.ShouldBe(MissionKind.Beg);
        read.Missions.ShouldHaveSingleItem().Standing.ShouldBeTrue();
        read.Summary.ShouldBe($"{rig.State.Identity.Name}, day 1, stage 9");
        File.Delete(rig.Get<SaveOptions>().Path);
    }

    // Nine in the morning of the first day, with duties just learned.
    private GameRig Settled()
    {
        GameRig rig = new();
        rig.Cult.Stage = 9;
        rig.Cult.SanctumLevel = 2;
        rig.State.Minutes = 9 * 60;
        return rig;
    }

    private Person Follower(GameRig rig)
    {
        Person person = rig.State.People.First(person => !person.IsFollower && person.Role is Role.Drifter or Role.Student);
        rig.Get<IFlock>().Join(person);
        return person;
    }
}
