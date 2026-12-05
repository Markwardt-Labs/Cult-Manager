namespace Markwardt.CultManager;

internal sealed class RulesTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void OnlyThoseBrokenOutOfJailComeBackMoreDevoted()
    {
        GameRig rig = new();
        Person follower = rig.State.People.First(person => person.Role == Role.Drifter);
        rig.Get<IFlock>().Join(follower);

        double Freed(MissionKind kind)
        {
            rig.Get<IFlock>().Jail(follower, 1);
            follower.Loyalty = 50;
            rig.Get<IMissionOutcomes>().Apply(new Mission { Id = 1, Kind = kind, Site = rig.Session.Town.First(SiteKind.PoliceStation).Id, Members = [0] }, true);
            follower.JailedUntil.ShouldBe(0);
            return follower.Loyalty;
        }

        Freed(MissionKind.Bail).ShouldBe(50);
        Freed(MissionKind.Jailbreak).ShouldBe(70);
    }

    [Test]
    public void ThereAreTwentySixStagesInFourActs()
    {
        StageCatalog stages = new();

        stages.All.Select(stage => stage.Number).ShouldBe(Enumerable.Range(1, 26));
        stages.All.Select(stage => stage.Act).Distinct().ShouldBe([1, 2, 3, 4]);
    }

    [Test]
    public void EveryFeatureIsRevealedExactlyOnce()
        => new StageCatalog().All.SelectMany(stage => stage.Reveals).ShouldBe(Enum.GetValues<Feature>(), ignoreOrder: true);

    [Test]
    public void ANewGameShowsAlmostNothing()
    {
        GameRig rig = new();
        IUnlocks unlocks = rig.Get<IUnlocks>();

        // The time controls alone are there from the start: a day is long.
        Enum.GetValues<Feature>().Where(unlocks.Has).ShouldBe([Feature.Speed]);
        rig.Cult.Money.ShouldBe(0);
        rig.State.Prophet.Home.ShouldBe(rig.Session.Town.First(SiteKind.Park).Id);
        new MissionCatalog().All.Where(mission => mission.Stage <= 1).ShouldBeEmpty();
        rig.Get<IDuties>().Offered.ShouldBe([DutyKind.Beg]);
    }

    [Test]
    public void EveryMissionKindIsDefined()
        => new MissionCatalog().All.Select(mission => mission.Kind).ShouldBe(Enum.GetValues<MissionKind>(), ignoreOrder: true);

    [Test]
    public void EveryDutyAndApproachIsDefined()
    {
        DutyCatalog catalog = new();

        catalog.All.Select(duty => duty.Kind).ShouldBe(Enum.GetValues<DutyKind>(), ignoreOrder: true);
        Enum.GetValues<Approach>().Select(approach => catalog.Get(approach).Approach).ShouldBe(Enum.GetValues<Approach>());
    }

    [Test]
    public void AGatheringNeedsSomebodyToCome()
    {
        GameRig rig = new();
        rig.Cult.Stage = 10;
        rig.Cult.Money = 100;
        rig.Cult.Supplies = 20;
        rig.State.Minutes = 18 * 60;
        IMissionBoard board = rig.Get<IMissionBoard>();
        board.Refusal(MissionKind.Meeting).ShouldNotBeNull();
        board.Refusal(MissionKind.Vigil).ShouldNotBeNull();

        board.Refusal(MissionKind.Meeting).ShouldBe("Needs 3 free people.");
        Helpers(rig, 3);

        List<Person> drifters = [.. rig.State.People.Where(person => person.Role == Role.Drifter).Take(2)];
        foreach (Person drifter in drifters)
        {
            drifter.Known = true;
            drifter.Activity = Activity.Relaxing;
        }

        // A meeting is for those still to be won over, a vigil for those who already trust completely.
        board.Refusal(MissionKind.Meeting).ShouldBeNull();
        board.Refusal(MissionKind.Vigil).ShouldNotBeNull();
        drifters[0].Confidence = rig.Get<IRecruiting>().Trust;

        board.Refusal(MissionKind.Meeting).ShouldBeNull();
        board.Refusal(MissionKind.Vigil).ShouldBeNull();
    }

    [Test]
    public void ACampaignEndsWithItsLastVoice()
    {
        GameRig rig = new();
        rig.Cult.Campaign = Campaign.Hope;

        rig.Get<IDailyRound>().Hour();

        rig.Cult.Campaign.ShouldBe(Campaign.None);
    }

    [Test]
    public void MendingNeedsSomebodyHurt()
    {
        GameRig rig = new();
        rig.Cult.DarkLevel = 2;
        rig.Cult.Essence = 100;

        rig.Get<ISorcery>().Refusal(SpellKind.Mend).ShouldNotBeNull();
    }

    [Test]
    public void LaunchingPaysTheCostAndBusiesTheTeam()
    {
        GameRig rig = Gatherer();
        IMissionBoard board = rig.Get<IMissionBoard>();
        Site home = rig.Get<IHeadquarters>().Base;

        List<int> team = [0, .. rig.State.Followers.Select(person => person.Id)];

        string? refusal = board.Launch(MissionKind.Meeting, home.Id, team);

        refusal.ShouldBeNull();
        rig.Cult.Supplies.ShouldBe(18);
        rig.State.Prophet.Mission.ShouldNotBe(0);
        board.Launch(MissionKind.Meeting, home.Id, team).ShouldNotBeNull();
    }

    [Test]
    public void AMeetingFinishesAndCounts()
    {
        GameRig rig = Gatherer();
        rig.Get<IMissionBoard>().Launch(MissionKind.Meeting, rig.Get<IHeadquarters>().Base.Id, [0, .. rig.State.Followers.Select(person => person.Id)]).ShouldBeNull();

        rig.Run(900);

        rig.Cult.Count(Counter.Meetings).ShouldBe(1);
        rig.State.Missions.ShouldBeEmpty();
        rig.State.Prophet.Mission.ShouldBe(0);
    }

    [Test]
    public void RecallingFreesTheTeam()
    {
        GameRig rig = Gatherer();
        IMissionBoard board = rig.Get<IMissionBoard>();
        board.Launch(MissionKind.Meeting, rig.Get<IHeadquarters>().Base.Id, [0, .. rig.State.Followers.Select(person => person.Id)]).ShouldBeNull();

        board.Recall(rig.State.Missions[0]);

        rig.State.Missions.ShouldBeEmpty();
        rig.State.Prophet.Mission.ShouldBe(0);
    }

    [Test]
    public void MetObjectivesAdvanceTheStage()
    {
        GameRig rig = new();
        rig.Cult.Tally(Counter.Begs);
        rig.Cult.Tally(Counter.Begs);
        rig.Cult.Money = 8;

        rig.Get<IProgression>().Check();

        rig.Cult.Stage.ShouldBe(2);
        rig.Get<IUnlocks>().Has(Feature.Prospects).ShouldBeTrue();
    }

    [Test]
    public void AMayorVotedOutIsNotBlackmailed()
    {
        GameRig rig = new();
        rig.State.NextOfficial.ShouldNotBeNull().Role.ShouldBe(Role.Mayor);

        rig.Cult.ElectionWon = true;

        rig.State.NextOfficial.ShouldNotBeNull().Role.ShouldBe(Role.Councillor);
    }

    [Test]
    public void TakingTheTownKeepsHowManyWereThere()
    {
        GameRig rig = new();
        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Drifter));
        rig.Cult.Stage = 26;
        rig.Cult.DarkLevel = 4;
        rig.Cult.Tally(Counter.FinalRites);

        rig.Get<IProgression>().Check();

        rig.State.Finished.ShouldBeTrue();
        rig.State.FinishedFaithful.ShouldBe(1);
    }

    [Test]
    public void ConvertedOfficialsCountAsHeld()
    {
        GameRig rig = new();
        rig.Cult.Stage = 22;
        foreach (Person official in rig.State.People.Where(person => person.Role is Role.Mayor or Role.Councillor))
        {
            official.IsFollower = true;
        }

        rig.Get<IProgression>().Check();

        rig.Cult.Stage.ShouldBe(23);
    }

    [Test]
    public void MovingUpRaisesTheCap()
    {
        GameRig rig = new();
        rig.Cult.Stage = 5;
        rig.Cult.Money = 100;

        rig.Get<IHeadquarters>().Expand().ShouldBeTrue();

        rig.Get<IFlock>().Capacity.ShouldBe(3);
        rig.Cult.Money.ShouldBe(70);
        rig.State.Prophet.Home.ShouldBe(rig.Session.Town.First(SiteKind.Motel).Id);
        rig.Get<IHeadquarters>().Expand().ShouldBeFalse();
    }

    [Test]
    public void SpellsNeedDepth()
    {
        GameRig rig = new();
        rig.Cult.Essence = 100;
        ISorcery sorcery = rig.Get<ISorcery>();
        sorcery.Refusal(SpellKind.Veil).ShouldNotBeNull();

        rig.Cult.DarkLevel = 1;
        rig.Cult.Heat = 50;

        sorcery.Cast(SpellKind.Veil).ShouldBeTrue();
        rig.Cult.Heat.ShouldBe(30);
        rig.Cult.Essence.ShouldBe(85);
        sorcery.Refusal(SpellKind.Veil).ShouldNotBeNull();
        sorcery.Refusal(SpellKind.Hex).ShouldNotBeNull();
    }

    [Test]
    public void TheTownGoesAboutItsDay()
    {
        GameRig rig = new();

        rig.Run(300);
        int atWork = rig.State.People.Count(person => person.Work >= 0 && person.Goal == person.Work);
        rig.Run(1440 + (3 * 60) - rig.State.Minutes);
        int atHome = rig.State.People.Count(person => !person.IsProphet && person.Goal == person.Home);

        atWork.ShouldBeGreaterThan(30);
        atHome.ShouldBeGreaterThan(rig.State.People.Count * 3 / 4);
    }

    // Six in the evening with an acquaintance to invite.
    private GameRig Gatherer()
    {
        GameRig rig = new();
        rig.Cult.Stage = 8;
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Money = 100;
        rig.Cult.Supplies = 20;
        rig.State.Minutes = 18 * 60;
        rig.State.NextHappening = 1e12;
        Person acquaintance = rig.State.People.First(person => person.Role == Role.Retiree);
        acquaintance.Known = true;
        acquaintance.Confidence = 20;
        acquaintance.Activity = Activity.Relaxing;
        Helpers(rig, 2);
        return rig;
    }

    private void Helpers(GameRig rig, int count)
    {
        foreach (Person person in rig.State.People.Where(person => person.Role == Role.Student).Take(count).ToList())
        {
            rig.Get<IFlock>().Join(person);
        }
    }
}
