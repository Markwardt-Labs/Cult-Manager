namespace Markwardt.CultManager;

internal sealed class LateGameTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        rig.Cult.ReputationLevel = 10;
        rig.Cult.SanctumLevel = 4;
        rig.Cult.Funds = 500;
        rig.Cult.Supplies = 50;
        rig.Cult.Essence = 100;
        rig.Cult.DarkLevel = 2;
        rig.Cult.Relics.Add(Relic.BlackCodex);
        rig.State.Minutes = 12 * 60;
    }

    [Test]
    public void APrecinctWhoseChiefFollowsIsNotStormed()
    {
        Site station = rig.Session.Town.First(SiteKind.PoliceStation);
        for (int i = 0; i < 8; i++)
        {
            Follower();
        }

        rig.Get<IMissionBoard>().Refusal(MissionKind.StormPrecinct).ShouldBeNull();

        rig.Get<IFlock>().Join(rig.State.People.First(person => person.Owns == station.Id));

        rig.Get<IMissionBoard>().Refusal(MissionKind.StormPrecinct).ShouldBe("The precinct already answers to you.");
    }

    [Test]
    public void KindlingWarmsTheLeastLoyalAndIsNotWastedOnAWarmFlock()
    {
        Person wavering = Follower();
        Person devoted = Follower();
        wavering.Loyalty = 40;
        devoted.Loyalty = 97;
        rig.Cult.DarkLevel = 2;
        rig.Cult.Essence = 100;
        ISorcery sorcery = rig.Get<ISorcery>();

        sorcery.Cast(SpellKind.Kindle).ShouldBeTrue();

        wavering.Loyalty.ShouldBe(52);
        devoted.Loyalty.ShouldBe(97);
        rig.Cult.Essence.ShouldBe(82);
        foreach (Person person in rig.State.Followers)
        {
            person.Loyalty = 100;
        }

        rig.State.Minutes += 1440;
        sorcery.Refusal(SpellKind.Kindle).ShouldBe("Every heart is already warm.");
    }

    [Test]
    public void BountyFillsTheLarderByTheNumberOfFollowersWithAFloor()
    {
        rig.Cult.DarkLevel = 3;
        rig.Cult.Essence = 100;
        rig.Cult.Supplies = 0;
        ISorcery sorcery = rig.Get<ISorcery>();

        sorcery.Cast(SpellKind.Bounty).ShouldBeTrue();

        rig.Cult.Supplies.ShouldBe(10);
        rig.Cult.Essence.ShouldBe(75);
        sorcery.Refusal(SpellKind.Bounty).ShouldNotBeNull();
        for (int i = 0; i < 8; i++)
        {
            Follower();
        }

        rig.State.Minutes += 1440;
        sorcery.Cast(SpellKind.Bounty).ShouldBeTrue();
        rig.Cult.Supplies.ShouldBe(10 + (2 * rig.State.Followers.Count()));
    }

    [Test]
    public void NoMendingIsWastedOnAFightWithNobodyHurt()
    {
        Person defender = Follower();
        rig.Get<IBattlefield>().Start(0, rig.Get<IHeadquarters>().Base.Id, [defender.Id], 3, 0);
        ISorcery sorcery = rig.Get<ISorcery>();

        sorcery.Refusal(SpellKind.Mend).ShouldBe("Nobody is hurt.");

        rig.State.Skirmishes[0].Fighters[0].Health -= 5;
        sorcery.Refusal(SpellKind.Mend).ShouldBeNull();
    }

    [Test]
    public void NoDreadIsWastedOnOfficersAlreadyFrozen()
    {
        rig.Cult.DarkLevel = 4;
        rig.Cult.Essence = 500;
        Person defender = Follower();
        IBattlefield battlefield = rig.Get<IBattlefield>();
        battlefield.Start(0, rig.Get<IHeadquarters>().Base.Id, [defender.Id], 3, 0);
        ISorcery sorcery = rig.Get<ISorcery>();

        sorcery.Refusal(SpellKind.Dread).ShouldBeNull();

        battlefield.Terrify(10);

        battlefield.Frozen.ShouldBeTrue();
        sorcery.Refusal(SpellKind.Dread).ShouldBe("They are already frozen with dread.");
    }

    [Test]
    public void ALossToTheClockIsToldApartFromBeingBeatenDown()
    {
        Person defender = Follower();
        IBattlefield battlefield = rig.Get<IBattlefield>();
        battlefield.Start(0, rig.Get<IHeadquarters>().Base.Id, [defender.Id], 3, 0);
        rig.State.Skirmishes[0].Elapsed = 149.95;

        battlefield.Update(0.1);

        rig.News.ShouldContain(item => item.Text == "Time runs out and the law arrives in numbers.");
    }

    [Test]
    public void ASlowSpellSaysHowLongItStillNeeds()
    {
        rig.Cult.Heat = 80;
        ISorcery sorcery = rig.Get<ISorcery>();

        sorcery.Cast(SpellKind.Veil).ShouldBeTrue();

        sorcery.Refusal(SpellKind.Veil).ShouldBe("Still gathering: 6 h to go.");
    }

    [Test]
    public void AnOfferingSaysWhenTooFewCanBeGiven()
    {
        IDarkArts arts = rig.Get<IDarkArts>();
        Person first = Follower();
        Follower();
        arts.Shortage.ShouldNotBeNull().ShouldStartWith("Too few of yours");

        Follower();
        arts.Shortage.ShouldNotBeNull().ShouldStartWith("Too few of your Acolytes");

        first.Rank = Rank.Acolyte;
        arts.Shortage.ShouldBeNull();
    }

    [Test]
    public void ABusinessLostWithItsHeadIsToldOf()
    {
        Site diner = rig.Session.Town.First(SiteKind.Diner);
        Person head = rig.State.People.First(person => person.Owns == diner.Id);
        rig.Get<IFlock>().Join(head);

        rig.Get<IFlock>().Lose(head, "Gone.");

        rig.News.Last().Text.ShouldBe($"{diner.Name} is no longer yours.");
    }

    private Person Follower()
    {
        Person person = rig.State.People.First(person => !person.IsFollower && person.Owns < 0 && person.Role is Role.Retiree or Role.Student or Role.Drifter);
        rig.Get<IFlock>().Join(person);
        return person;
    }

    [Test]
    public void EveryPatronHasANameAndSaysWhatItGives()
    {
        foreach (Patron patron in Enum.GetValues<Patron>().Where(patron => patron != Patron.None))
        {
            patron.Title.ShouldNotBeEmpty();
            patron.Effect.ShouldNotBeEmpty();
        }

        new GameRig().Get<IDailyRound>().CampaignCost.ShouldBeGreaterThan(0);
    }
}
