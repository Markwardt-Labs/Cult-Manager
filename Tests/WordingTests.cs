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
    public void WhatIsFoundInTheTrashReadsAsASentence()
    {
        GameRig rig = new();
        rig.Cult.Stage = 8;
        int written = rig.State.Journal.Count;

        rig.Get<IMissionBoard>().Order(MissionKind.Dig).ShouldBeNull();
        rig.Run(180);

        string report = rig.State.Journal.Skip(written).First(entry => entry.Text.Contains('$')).Text;
        report.ShouldContain(" and ");
        report.ShouldNotContain(". and");
        report.ShouldNotContain("1 supplies");
    }

    private double Under(GameRig rig, Sky sky)
        => Enumerable.Range(4, 400).Select(block => (double)(block * spell)).First(time => rig.Get<IWeather>().At(time) == sky);
}
