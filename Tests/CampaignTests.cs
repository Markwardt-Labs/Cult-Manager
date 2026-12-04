namespace Markwardt.CultManager;

internal sealed class CampaignTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void CampaignCanBeFinished()
    {
        foreach (int seed in new[] { 1234 })
        {
            GameRig rig = new(seed);
            CultBot bot = new(rig);

            bot.Play(120);

            GD.Print($"Seed {seed}: {bot.Report()}");
            rig.State.Finished.ShouldBeTrue(bot.Report());
        }
    }
}
