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
            foreach (int level in new[] { 8, 9, 10, 11 })
            {
                (bot.Reached[level + 1] - bot.Reached[level]).ShouldBeGreaterThanOrEqualTo(level == 10 ? 3 : 2, $"level {level} was got through too fast: {bot.Report()}");
            }
        }
    }
}
