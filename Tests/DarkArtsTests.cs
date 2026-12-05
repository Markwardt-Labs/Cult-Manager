namespace Markwardt.CultManager;

internal sealed class DarkArtsTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IDarkArts arts = null!;
    private List<Person> followers = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        rig.Cult.ReputationLevel = 9;
        rig.Cult.SanctumLevel = 4;
        rig.Cult.Relics.Add(Relic.BlackCodex);
        arts = rig.Get<IDarkArts>();
        followers = [.. rig.State.People.Where(person => person.Role == Role.Retiree).Take(8)];
        followers.ForEach(rig.Get<IFlock>().Join);
    }

    [Test]
    public void AnOfferingTakesTheFollowerAndOpensADepth()
    {
        arts.Offer([followers[0].Id]).ShouldBeTrue();

        followers[0].Gone.ShouldBeTrue();
        followers[0].IsFollower.ShouldBeFalse();
        rig.Cult.DarkLevel.ShouldBe(1);
        rig.Cult.Essence.ShouldBeGreaterThan(0);
        rig.Get<ICrowds>().Visible(followers[0]).ShouldBeFalse();
    }

    [Test]
    public void DeeperDemandsMore()
    {
        arts.Offer([followers[0].Id]);
        arts.Refusal([followers[1].Id, followers[2].Id]).ShouldNotBeNull();
        rig.State.Minutes += 2881;

        arts.Offer([followers[1].Id]).ShouldBeFalse();
        arts.Offer([followers[1].Id, followers[2].Id]).ShouldBeTrue();

        // The third depth wants an Acolyte among them.
        rig.State.Minutes += 2881;
        arts.Refusal([followers[3].Id, followers[4].Id, followers[5].Id]).ShouldNotBeNull();
        followers[3].Rank = Rank.Acolyte;
        arts.Refusal([followers[3].Id, followers[4].Id, followers[5].Id]).ShouldBeNull();
    }

    [Test]
    public void HeadsOfBusinessesCannotBeGiven()
    {
        Person owner = rig.State.People.First(person => person.Owns >= 0);
        rig.Get<IFlock>().Join(owner);

        arts.Eligible(owner).ShouldBeFalse();
    }

    [Test]
    public void PromotionNeedsDepthAndPaysInSkill()
    {
        rig.Cult.Funds = 100000;
        rig.Cult.Essence = 100;
        followers[0].Loyalty = 80;
        arts.Promote(followers[0]).ShouldBeFalse();
        rig.Cult.DarkLevel = 2;
        int charm = followers[0].Level(Skill.Charm);

        arts.Promote(followers[0]).ShouldBeTrue();

        followers[0].Rank.ShouldBe(Rank.Acolyte);
        followers[0].Level(Skill.Charm).ShouldBe(charm + 2);
        rig.Cult.Funds.ShouldBe(80000);
    }

    [Test]
    public void TheProphetKeepsWhatTheyHaveLearned()
    {
        Person prophet = rig.State.Prophet;
        prophet.Skills[(int)Skill.Charm] += 2;
        rig.Cult.SanctumLevel = 4;

        arts.Offer([followers[0].Id]);
        arts.Grow();

        prophet.Level(Skill.Charm).ShouldBe(3 + 2 + 2 + 1);
        prophet.Level(Skill.Occult).ShouldBe(1 + 2);
    }

    [Test]
    public void TheOfferingIsLedByNight()
    {
        IMissionBoard board = rig.Get<IMissionBoard>();
        rig.State.Minutes = 12 * 60;
        board.Sacrifice([followers[0].Id]).ShouldNotBeNull();
        rig.State.Minutes = 22 * 60;

        board.Sacrifice([followers[0].Id]).ShouldBeNull();
        rig.Run(300);

        followers[0].Gone.ShouldBeTrue();
        rig.Cult.DarkLevel.ShouldBe(1);
        rig.State.Missions.ShouldBeEmpty();
    }
}
