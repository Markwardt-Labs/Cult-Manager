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
        rig.Cult.Money = 1000;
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
        rig.Cult.Money = 0;
        rig.Cult.Heat = 100;
        rig.Cult.Upgrades.Add(Upgrade.Dormitory);
        rig.Cult.Patron = Patron.DrownedMother;
        follower.Rank = Rank.Acolyte;
        Person second = rig.State.People.Where(person => person.Role == Role.Drifter).ElementAt(1);
        rig.Get<IFlock>().Join(second);
        second.Rank = Rank.Acolyte;
        // The jailed pay no tithe, so the bills go unmet.
        follower.JailedUntil = second.JailedUntil = double.MaxValue;

        Mood mood = daily.Spirits();
        double before = follower.Loyalty;
        daily.Midnight();

        mood.Causes.Select(cause => cause.Cause).ShouldBe(["Unpaid bills", "Police attention", "The dormitory", "The Drowned Mother", "Acolytes among them"]);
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
    public void ThoseLetOutBeforeMidnightPayThatNight()
    {
        rig.Cult.SanctumLevel = 1;
        rig.Cult.Money = 0;
        follower.JailedUntil = rig.State.Minutes + 60;

        Accounts accounts = daily.Forecast();
        daily.Spirits().Causes[0].Cause.ShouldBe(accounts.Net < 0 ? "Unpaid bills" : "Fed and housed");
        accounts.Tithes.ShouldBeGreaterThan(0);

        follower.JailedUntil = rig.State.Minutes + 1440;
        daily.Forecast().Tithes.ShouldBe(0);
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
        words.ShouldContain("as do meetings.");
    }

    [Test]
    public void LoyaltyIsNotSpokenOfEarly()
    {
        rig.Cult.ReputationLevel = 2;

        rig.Get<ILedger>().Loyalty.ShouldBe("Followers and the room your home has");
    }
}
