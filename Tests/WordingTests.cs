namespace Markwardt.CultManager;

internal sealed class WordingTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void TheDaysDutiesReadAsASentence()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 4;
        rig.State.DutyTake.Funds = 4;
        rig.State.DutyTake.Supplies = 1;

        rig.Get<IDuties>().Hour(22);

        rig.News[^1].Text.ShouldBe("The day's duties brought 4 funds, 1 supply.");
    }
}
