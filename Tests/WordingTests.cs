namespace Markwardt.CultManager;

internal sealed class WordingTests(Node testScene) : TestClass(testScene)
{
    private readonly int spell = 360;

    [Test]
    public void TheForecastKeepsQuietAboutWhatHasNotBeenLearned()
    {
        GameRig rig = new();
        rig.State.Minutes = Under(rig, Sky.Rain);
        IAlmanac almanac = rig.Get<IAlmanac>();

        rig.Cult.ReputationLevel = 3;
        almanac.Words.ShouldContain("those who pass give a third less to begging.");
        almanac.Words.ShouldNotContain("bake");
        almanac.Words.ShouldNotContain("Theft");

        rig.Cult.ReputationLevel = 6;
        almanac.Words.ShouldContain("those who pass give a third less to begging and bake sales. Theft is easier.");
    }

    [Test]
    public void TheDaysDutiesReadAsASentence()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 4;
        rig.State.DutyTake.Money = 4;
        rig.State.DutyTake.Supplies = 1;

        rig.Get<IDuties>().Hour(22);

        rig.State.Journal[^1].Text.ShouldBe("The day's duties brought $4, 1 supply.");
    }

    private double Under(GameRig rig, Sky sky)
        => Enumerable.Range(4, 400).Select(block => (double)(block * spell)).First(time => rig.Get<IWeather>().At(time) == sky);
}
