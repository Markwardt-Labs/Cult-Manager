namespace Markwardt.CultManager;

internal sealed class PublicWorksTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IPublicWorks works = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        works = rig.Get<IPublicWorks>();
        rig.Cult.ReputationLevel = 11;
        rig.Cult.Funds = 5000000;
        rig.Cult.Supplies = 100;
    }

    [Test]
    public void AGoodWorkIsPaidForOnceAndWarmsTheTown()
    {
        Person stranger = rig.State.People.First(person => !person.IsProphet && !person.IsFollower);
        double thought = stranger.Opinion;

        works.Fund(PublicWork.SoupKitchen).ShouldBeTrue();

        rig.Cult.Funds.ShouldBe(4600000);
        rig.Cult.Supplies.ShouldBe(80);
        stranger.Opinion.ShouldBe(Math.Min(100, thought + works.Goodwill));
        works.Fund(PublicWork.SoupKitchen).ShouldBeFalse();
        rig.Cult.Funds.ShouldBe(4600000);
    }

    [Test]
    public void NoneIsOfferedBeforeTheTownMattersOrToThoseWhoCannotPay()
    {
        rig.Cult.ReputationLevel = 10;
        works.Refusal(PublicWork.ClinicWing).ShouldNotBeNull();

        rig.Cult.ReputationLevel = 11;
        rig.Cult.Funds = 599999;
        works.Refusal(PublicWork.ClinicWing).ShouldBe($"You need 600,000{Icon.Funds.Glyph}.");
    }

    [Test]
    public void EachLastsInItsOwnWay()
    {
        foreach (Person person in rig.State.People.Where(person => person.Role == Role.Drifter).Take(5).ToList())
        {
            rig.Get<IFlock>().Join(person);
        }

        Person follower = rig.State.Followers.First();
        IDailyRound daily = rig.Get<IDailyRound>();
        Accounts before = daily.Forecast();
        before.SuppliesUsed.ShouldBeGreaterThan(0);

        foreach (PublicWorkDefinition work in works.All)
        {
            works.Fund(work.Kind).ShouldBeTrue();
            rig.State.Minutes += 1440;
        }

        daily.Forecast().SuppliesUsed.ShouldBe(0);
        daily.Forecast().Cooling.ShouldBe(before.Cooling + 6);
        rig.Get<IFlock>().Hurt(follower, 12);
        follower.HurtUntil.ShouldBe(rig.State.Minutes + (6 * 60));
    }

    [Test]
    public void OnlyOneGoodWorkIsPaidForAnEvening()
    {
        works.Fund(PublicWork.Playground).ShouldBeTrue();

        works.Refusal(PublicWork.ReadingRoom).ShouldBe("The town needs till tomorrow to take in the last one.");
        works.Fund(PublicWork.ReadingRoom).ShouldBeFalse();

        rig.State.Minutes += 1440;

        works.Refusal(PublicWork.ReadingRoom).ShouldBeNull();
    }

    [Test]
    public void TheReadingRoomSpeedsInvestigations()
    {
        IDutyRules rules = rig.Get<IDutyRules>();
        double slow = rules.Search(DutyKind.StakeOut);

        works.Fund(PublicWork.ReadingRoom).ShouldBeTrue();

        rules.Search(DutyKind.StakeOut).ShouldBeLessThan(slow);
    }

    [Test]
    public void TheCommunityGardenAddsSuppliesEveryDay()
    {
        IDailyRound daily = rig.Get<IDailyRound>();
        int before = daily.Forecast().SuppliesGained;

        works.Fund(PublicWork.CommunityGarden).ShouldBeTrue();

        daily.Forecast().SuppliesGained.ShouldBe(before + 5);
        rig.Session.Town.Works.ShouldContain(plot => plot.Work == PublicWork.CommunityGarden);
    }

    [Test]
    public void ThePlaygroundWarmsTheTownEveryHour()
    {
        works.Fund(PublicWork.Playground).ShouldBeTrue();
        Person stranger = rig.State.People.First(person => !person.IsProphet && !person.IsFollower);
        stranger.Opinion = 0;

        rig.Get<IDailyRound>().Hour();

        stranger.Opinion.ShouldBeGreaterThan(0);
    }

    [Test]
    public void BuildingAWorkShutsItsPlotToWalkers()
    {
        WorkPlot plot = rig.Session.Town.Works.First(plot => plot.Work == PublicWork.Playground);
        rig.Session.Town.Walkable(plot.Origin).ShouldBeTrue();

        works.Fund(PublicWork.Playground).ShouldBeTrue();

        rig.Session.Town.Walkable(plot.Origin).ShouldBeFalse();
    }
}
