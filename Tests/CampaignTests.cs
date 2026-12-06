namespace Markwardt.CultManager;

internal sealed class CampaignTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void TheTownCanBeTaken()
    {
        foreach (int seed in new[] { 1234 })
        {
            GameRig rig = new(seed);
            CultBot bot = new(rig);

            bot.Play(200);

            GD.Print($"Seed {seed}: {bot.Report()}");
            (rig.State.Level > rig.Get<IReputationCatalog>().Valley).ShouldBeTrue(bot.Report());
        }
    }
}
