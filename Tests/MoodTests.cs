namespace Markwardt.CultManager;

internal sealed class MoodTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IDailyRound daily = null!;
    private Person follower = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        daily = rig.Get<IDailyRound>();
        rig.Cult.ReputationLevel = 5;
        rig.Cult.Funds = 1000;
        follower = rig.State.People.First(person => person.Role == Role.Drifter);
        rig.Get<IFlock>().Join(follower);
    }

    [Test]
    public void AGoodDayRaisesLoyaltyByWhatWasForeseen()
    {
        Mood mood = daily.Spirits();
        double before = follower.Loyalty;

        daily.Midnight();

        mood.Change.ShouldBe(3);
        follower.Loyalty.ShouldBe(before + mood.Change);
    }

    [Test]
    public void EveryCauseIsNamed()
    {
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Funds = 0;
        rig.Cult.Heat = 100;
        rig.Cult.Upgrades.Add(Upgrade.Dormitory);
        rig.Cult.Patron = Patron.DrownedMother;
        follower.Rank = Rank.Acolyte;
        Person second = rig.State.People.Where(person => person.Role == Role.Drifter).ElementAt(1);
        rig.Get<IFlock>().Join(second);
        second.Rank = Rank.Acolyte;

        Mood mood = daily.Spirits();
        double before = follower.Loyalty;
        daily.Midnight();

        mood.Causes.Select(cause => cause.Cause).ShouldBe(["Unpaid bills", Icon.Heat.Glyph, "The dormitory", "The Drowned Mother", "Acolytes among them"]);
        follower.Loyalty.ShouldBe(before + mood.Change);
    }

    [Test]
    public void HungerIsForeseenCountingWhatArrivesOvernight()
    {
        foreach (Person person in rig.State.People.Skip(1).Where(person => !person.IsFollower).Take(9).ToList())
        {
            rig.Get<IFlock>().Join(person);
        }

        rig.Cult.Supplies = 0;
        daily.Spirits().Causes[0].ShouldBe(("Not enough to eat", -10));

        rig.Cult.Upgrades.Add(Upgrade.Pantry);
        daily.Spirits().Causes[0].ShouldBe(("Fed and housed", 3));
    }

    [Test]
    public void FollowersBringNothingByBeingThere()
    {
        follower.Rank = Rank.HighPriest;
        rig.Cult.SanctumLevel = 0;
        rig.Cult.Funds = 100;
        int essence = rig.Cult.Essence;

        daily.Midnight();

        rig.Cult.Funds.ShouldBe(100);
        rig.Cult.Essence.ShouldBe(essence);
    }

    [Test]
    public void TheWaveringAreCountedAndWarnedOf()
    {
        IFlock flock = rig.Get<IFlock>();
        flock.Wavering.ShouldBe(0);

        follower.Loyalty = flock.Shaky - 1;

        flock.Wavering.ShouldBe(1);
        string words = rig.Get<ILedger>().Loyalty;
        words.ShouldContain("Loyalty at midnight  +3");
        words.ShouldContain($"Least loyal: {follower.Name}, 29%");
        words.ShouldContain("Wavering (under 30%): 1");
        words.ShouldContain("as do meetings and vigils.");
    }

    [Test]
    public void SomebodyWhoDropsIntoWaveringIsToldOfOnceAndNotWhileTheyStayThere()
    {
        rig.Cult.SanctumLevel = 2;
        rig.Cult.Funds = 0;
        follower.Loyalty = 31;

        daily.Midnight();

        follower.Loyalty.ShouldBe(21);
        follower.IsFollower.ShouldBeTrue();
        rig.News.Count(item => item.Text == $"{follower.Name} is wavering.").ShouldBe(1);

        daily.Midnight();

        rig.News.Count(item => item.Text == $"{follower.Name} is wavering.").ShouldBe(1);
    }

    [Test]
    public void LoyaltyIsNotSpokenOfEarly()
    {
        rig.Cult.ReputationLevel = 2;

        rig.Get<ILedger>().Loyalty.ShouldBe("Followers and the room your home has");
    }
}
