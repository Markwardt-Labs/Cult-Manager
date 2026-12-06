namespace Markwardt.CultManager;

internal sealed class NoticeTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IMissionBoard board = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        board = rig.Get<IMissionBoard>();
        rig.Cult.ReputationLevel = 6;
        rig.Cult.SanctumLevel = 3;
        rig.Cult.Funds = 500;
        rig.State.Minutes = 12 * 60;
        rig.State.NextHappening = 1e12;
    }

    [Test]
    public void AMissionGivenUpOfItsOwnAccordSaysSo()
    {
        Person follower = Follower();
        board.Launch(MissionKind.Burglary, board.Targets(MissionKind.Burglary)[0].Id, [follower.Id]).ShouldBeNull();

        rig.Get<IFlock>().Jail(follower, 1);
        board.Update(1);

        rig.State.Missions.ShouldBeEmpty();
        rig.News[^1].Text.ShouldBe("Burgle a House is given up. Nobody is left to carry it out.");
    }

    [Test]
    public void WhoeverComesOutOfTheCellsOrOffTheSickbedIsTold()
    {
        Person jailed = Follower();
        Person hurt = Follower();
        rig.Get<IFlock>().Jail(jailed, 0.1);
        rig.Get<IFlock>().Hurt(hurt, 2);

        jailed.Status(rig.State.Minutes).ShouldBe("In jail, 3 h to go");
        rig.Run(3 * 60);

        rig.News.ShouldContain(entry => entry.Text == $"{jailed.Name} is out of the cells.");
        rig.News.ShouldContain(entry => entry.Text == $"{hurt.Name} is on their feet again.");
    }

    [Test]
    public void AWhisperNobodyHearsCostsNothing()
    {
        rig.Cult.DarkLevel = 1;
        rig.Cult.Essence = 50;

        rig.Get<ISorcery>().Cast(SpellKind.Whisper, new Vector2(-100, -100)).ShouldBeFalse();

        rig.Cult.Essence.ShouldBe(50);
    }

    [Test]
    public void ATownAlreadyTakenIsNotTakenAgain()
    {
        rig.Cult.ReputationLevel = 12;
        rig.Cult.DarkLevel = 4;

        board.Refusal(MissionKind.FinalRite).ShouldNotBe("The town is already yours.");

        rig.Cult.ReputationLevel = 13;
        board.Refusal(MissionKind.FinalRite).ShouldBe("The town is already yours.");
    }

    [Test]
    public void BadNewsOfAnArrestIsHeard()
    {
        List<Cue> heard = [];
        rig.Get<ISignals>().Cued += heard.Add;

        rig.Get<IFlock>().Jail(Follower(), 1);

        heard.ShouldContain(Cue.Failure);
    }

    [Test]
    public void SendingAgainTakesAnotherAcolyteBeforeTheProphet()
    {
        Person first = Follower();
        Person second = Follower();
        (first.Rank, second.Rank) = (Rank.Acolyte, Rank.Acolyte);
        rig.State.Outings[MissionKind.Meeting] = new() { Site = rig.Get<IHeadquarters>().Base.Id, Members = [first.Id, Follower().Id, Follower().Id], AtHome = true };
        rig.Get<IFlock>().Jail(first, 1);

        Outing next = board.Next(MissionKind.Meeting)!;

        next.Members.ShouldContain(second.Id);
        next.Members.ShouldNotContain(rig.State.Prophet.Id);
    }

    [Test]
    public void ABillboardWarmsTheTownDayByDay()
    {
        Person worker = rig.State.People.First(person => person.Role == Role.Worker);
        worker.Susceptibility = 0.6;
        rig.Cult.Billboards.Add(rig.Session.Town.First(SiteKind.Billboard).Id);

        for (int hour = 0; hour < 24; hour++)
        {
            rig.Get<IDailyRound>().Hour();
        }

        rig.Get<IRecruiting>().Fade();

        worker.Opinion.ShouldBeGreaterThan(0.4);
    }

    [Test]
    public void CallingForOrderCalmsThePoliceOnlyForAsLongAsItAirs()
    {
        IDailyRound daily = rig.Get<IDailyRound>();
        rig.State.Minutes = (23 * 60) + 30;
        double quiet = daily.Forecast().Cooling;

        rig.Cult.Campaign = Campaign.Order;

        daily.Forecast().Cooling.ShouldBe(quiet + (10 / 24.0), 0.001);
        rig.State.Minutes = 30;
        daily.Forecast().Cooling.ShouldBe(quiet + 10, 0.001);
    }

    [Test]
    public void ARaidIsForecastForTheNextEveningOneCouldCome()
    {
        IPoliceWork police = rig.Get<IPoliceWork>();

        rig.State.Minutes = (4 * 1440) + (12 * 60);
        police.NextRaid.ShouldBe(5);
        rig.State.Minutes = (4 * 1440) + (22 * 60);
        police.NextRaid.ShouldBe(6);
        rig.Cult.LastRaidDay = 5;
        police.NextRaid.ShouldBe(7);
        rig.Cult.SanctumLevel = 0;
        police.NextRaid.ShouldBeNull();
    }

    [Test]
    public void AnAnswerShowsItsChanceAndAFollowersLoyalty()
    {
        Person follower = Follower();
        follower.Loyalty = 62;
        IHappenings happenings = rig.Get<IHappenings>();

        happenings.Raise(HappeningKind.WorriedFamily).ShouldBeTrue();

        happenings.Words(0).ShouldBe("Let them talk it out (62%)");
        happenings.Words(2).ShouldBe($"Feed them and show them around (500{Icon.Funds.Glyph})");
        happenings.Story.ShouldEndWith($"{follower.Name}'s loyalty: 62%.");
    }

    [Test]
    public void AnAnswerShowsEverythingItCosts()
    {
        IHappenings happenings = rig.Get<IHappenings>();
        rig.Cult.ReputationLevel = 10;
        for (int i = 0; i < 4; i++)
        {
            Follower();
        }

        happenings.Raise(HappeningKind.Murmurs).ShouldBeTrue();

        happenings.Words(0).ShouldBe($"Lay on a feast (30,000{Icon.Funds.Glyph}, 15{Icon.Supplies.Glyph})");
    }

    private Person Follower()
    {
        Person person = rig.State.People.First(person => !person.IsFollower && person.Role is Role.Drifter or Role.Student);
        rig.Get<IFlock>().Join(person);
        return person;
    }
}
