namespace Markwardt.CultManager;

internal sealed class HoldingsTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void WinningAnOwnerWinsTheBusiness()
    {
        GameRig rig = new();
        Person owner = Head(rig, SiteKind.Diner);
        IHoldings holdings = rig.Get<IHoldings>();
        holdings.Controls(SiteKind.Diner).ShouldBeFalse();

        rig.Get<IFlock>().Join(owner);

        holdings.Controls(SiteKind.Diner).ShouldBeTrue();
        rig.Get<IDutyRules>().Price(Approach.Meal).ShouldBe(0);
        rig.Get<IDailyRound>().Forecast().Business.ShouldBe(rig.Session.Town.First(SiteKind.Diner).Type.Income);
    }

    [Test]
    public void TheBanksGiftIsToldFromWhatItPays()
    {
        GameRig rig = new();
        IHoldings holdings = rig.Get<IHoldings>();

        string gift = holdings.Gift(SiteKind.Bank).ShouldNotBeNull();

        gift.ShouldContain(holdings.BankLimit.AsFunds);
        gift.ShouldContain($"{100 / holdings.BankShare}%");
    }

    [Test]
    public void EveryBusinessAndOfficeHasAHead()
    {
        GameRig rig = new();
        IHoldings holdings = rig.Get<IHoldings>();

        foreach (Site site in rig.Session.Town.Sites.Where(site => holdings.Gift(site.Kind) is not null))
        {
            holdings.Head(site.Id).ShouldNotBeNull(site.Name);
        }
    }

    [Test]
    public void AMayorElectedDropsChargesAsOneConvertedDoes()
    {
        GameRig rig = new();
        IHoldings holdings = rig.Get<IHoldings>();
        rig.Cult.Heat = 60;
        holdings.Use(PowerKind.DropCharges).ShouldBeFalse();

        rig.Cult.ElectionWon = true;

        holdings.Use(PowerKind.DropCharges).ShouldBeTrue();
        rig.Cult.Heat.ShouldBe(20);
    }

    [Test]
    public void ThePoliceChiefFreesTheJailed()
    {
        GameRig rig = new();
        IFlock flock = rig.Get<IFlock>();
        IHoldings holdings = rig.Get<IHoldings>();
        Person prisoner = rig.State.People.First(person => person.Role == Role.Retiree);
        flock.Join(prisoner);
        flock.Jail(prisoner, 3);
        holdings.Use(PowerKind.ReleasePrisoners).ShouldBeFalse();

        flock.Join(Head(rig, SiteKind.PoliceStation));

        holdings.Use(PowerKind.ReleasePrisoners).ShouldBeTrue();
        prisoner.JailedUntil.ShouldBe(0);
        holdings.Refusal(PowerKind.ReleasePrisoners).ShouldNotBeNull();
    }

    [Test]
    public void TheFireStationMendsTheFaithfulFaster()
    {
        GameRig rig = new();
        IFlock flock = rig.Get<IFlock>();
        Person patient = rig.State.People.First(person => person.Role == Role.Retiree);
        flock.Join(patient);
        flock.Hurt(patient, 10);
        double plain = patient.HurtUntil - rig.State.Minutes;

        flock.Join(Head(rig, SiteKind.FireStation));
        flock.Hurt(patient, 10);

        (patient.HurtUntil - rig.State.Minutes).ShouldBe(plain * 0.67, 0.001);
    }

    [Test]
    public void TheSchoolTeachesFasterThanPracticeAlone()
    {
        int plain = Gains(false);

        int taught = Gains(true);

        taught.ShouldBeGreaterThan(plain);
    }

    [Test]
    public void TheNewspaperCoolsPoliceAttentionAndTheRadioWarmsTheTown()
    {
        GameRig rig = new();
        IFlock flock = rig.Get<IFlock>();
        IHoldings holdings = rig.Get<IHoldings>();
        rig.Cult.Heat = 60;
        Person stranger = rig.State.People.First(person => !person.IsProphet && !person.IsFollower && person.Owns < 0);
        stranger.Opinion = 0;
        holdings.Use(PowerKind.Retraction).ShouldBeFalse();
        holdings.Use(PowerKind.Broadcast).ShouldBeFalse();

        flock.Join(Head(rig, SiteKind.Newspaper));
        flock.Join(Head(rig, SiteKind.RadioStation));

        holdings.Use(PowerKind.Retraction).ShouldBeTrue();
        rig.Cult.Heat.ShouldBe(60 - holdings.Relief);
        holdings.Use(PowerKind.Retraction).ShouldBeFalse();
        holdings.Use(PowerKind.Broadcast).ShouldBeTrue();
        stranger.Opinion.ShouldBeGreaterThan(0);
    }

    [Test]
    public void TheSupermarketGivesSuppliesAndTheLibraryFindsStrangers()
    {
        GameRig rig = new();
        IFlock flock = rig.Get<IFlock>();
        IHoldings holdings = rig.Get<IHoldings>();
        int supplies = rig.Cult.Supplies;
        holdings.Use(PowerKind.FoodDrive).ShouldBeFalse();
        holdings.Use(PowerKind.Records).ShouldBeFalse();

        flock.Join(Head(rig, SiteKind.Supermarket));
        flock.Join(Head(rig, SiteKind.Library));
        int unknown = rig.State.People.Count(person => !person.Known && !person.IsProphet && !person.IsFollower);

        holdings.Use(PowerKind.FoodDrive).ShouldBeTrue();
        rig.Cult.Supplies.ShouldBe(supplies + holdings.DriveSupplies);
        holdings.Use(PowerKind.FoodDrive).ShouldBeFalse();
        holdings.Use(PowerKind.Records).ShouldBeTrue();
        rig.State.People.Count(person => !person.Known && !person.IsProphet && !person.IsFollower).ShouldBe(unknown - holdings.RecordsFound);
    }

    [Test]
    public void TheChurchBlessingShoresUpLoyaltyUntilEverybodyIsSure()
    {
        GameRig rig = new();
        IFlock flock = rig.Get<IFlock>();
        IHoldings holdings = rig.Get<IHoldings>();
        Person priest = Head(rig, SiteKind.Church);
        flock.Join(priest);
        priest.Loyalty = 50;
        holdings.Use(PowerKind.Blessing).ShouldBeTrue();
        priest.Loyalty.ShouldBe(60);
        holdings.Use(PowerKind.Blessing).ShouldBeFalse();

        rig.Cult.PowerReady.Clear();
        rig.State.Followers.ToList().ForEach(person => person.Loyalty = 100);

        holdings.Refusal(PowerKind.Blessing).ShouldBe("Everybody is sure already.");
    }

    private int Gains(bool school)
    {
        GameRig rig = new();
        IFlock flock = rig.Get<IFlock>();
        Person student = rig.State.People.First(person => person.Role == Role.Retiree);
        flock.Join(student);
        if (school)
        {
            flock.Join(Head(rig, SiteKind.School));
        }

        int before = student.Skills[(int)Skill.Charm];
        for (int i = 0; i < 12; i++)
        {
            flock.Train(student, Skill.Charm);
        }

        return student.Skills[(int)Skill.Charm] - before;
    }

    private Person Head(GameRig rig, SiteKind kind)
        => rig.Get<IHoldings>().Head(rig.Session.Town.First(kind).Id)!;
}
