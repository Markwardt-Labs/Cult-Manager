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

        rig.Cult.Stage = 6;
        almanac.Words.ShouldContain("begging brings a third less.");
        almanac.Words.ShouldNotContain("bake");
        almanac.Words.ShouldNotContain("Theft");

        rig.Cult.Stage = 11;
        almanac.Words.ShouldContain("begging and bake sales bring a third less. Theft is easier.");
    }

    [Test]
    public void TheDaysDutiesReadAsASentence()
    {
        GameRig rig = new();
        rig.Cult.Stage = 8;
        rig.State.DutyTake.Money = 4;
        rig.State.DutyTake.Supplies = 1;

        rig.Get<IDuties>().Hour(22);

        rig.State.Journal[^1].Text.ShouldBe("The day's duties brought $4, 1 supply.");
    }

    private double Under(GameRig rig, Sky sky)
        => Enumerable.Range(4, 400).Select(block => (double)(block * spell)).First(time => rig.Get<IWeather>().At(time) == sky);
}
