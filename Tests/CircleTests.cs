namespace Markwardt.CultManager;

internal sealed class CircleTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private ICircles circles = null!;
    private Person target = null!;
    private Person housemate = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        circles = rig.Get<ICircles>();
        rig.Cult.SanctumLevel = 6;
        rig.Cult.ReputationLevel = 10;
        // Somebody ordinary, so that what is said to them makes a difference that can be counted.
        target = rig.State.People.Skip(1).First(person => person.Role == Role.Retiree && person.Wealth <= 2 && circles.Of(person).Count(other => other.Home == person.Home) >= 2);
        housemate = circles.Of(target)[0];
    }

    [Test]
    public void ACircleIsThoseUnderTheSameRoofOrAtTheSameWork()
    {
        IReadOnlyList<Person> circle = circles.Of(target);

        circle.ShouldAllBe(other => other.Home == target.Home || other.Work == target.Work);
        // A tent sleeps one, so the camp stands in for a household.
        Person camper = rig.State.People.First(person => rig.Session.Town.Sites[person.Home].Kind == SiteKind.Tent);
        circles.Of(camper).ShouldNotBeEmpty();
        circles.Tie(camper, circles.Of(camper)[0]).ShouldBe("camps beside them");
        circle.ShouldNotContain(target);
        circle.ShouldNotContain(rig.State.Prophet);
        circles.Of(rig.State.Prophet).ShouldBeEmpty();
        circles.Tie(target, housemate).ShouldBe("shares their roof");
    }

    [Test]
    public void WorkmatesCountButTheJoblessAreNotWorkmates()
    {
        Person worker = rig.State.People.First(person => person.Role == Role.Worker);
        Person mate = circles.Of(worker).First(other => other.Home != worker.Home);

        mate.Work.ShouldBe(worker.Work);
        circles.Tie(worker, mate).ShouldBe("works with them");

        Person retiree = rig.State.People.First(person => person.Role == Role.Retiree);
        circles.Of(retiree).ShouldAllBe(other => other.Home == retiree.Home);
    }

    [Test]
    public void FollowersVouchUpToTwoAndNotFromJail()
    {
        circles.Sway(target).ShouldBe(1);

        housemate.IsFollower = true;
        circles.Sway(target).ShouldBe(1.2, 0.001);

        foreach (Person other in circles.Of(target))
        {
            other.IsFollower = true;
        }

        circles.Sway(target).ShouldBe(1.4, 0.001);

        foreach (Person other in circles.Of(target))
        {
            other.JailedUntil = rig.State.Minutes + 100;
        }

        circles.Vouchers(target).ShouldBeEmpty();
        circles.Sway(target).ShouldBe(1);
    }

    [Test]
    public void AVoucherMakesTrustAndRitesGoFurther()
    {
        IRecruiting recruiting = rig.Get<IRecruiting>();
        int alone = recruiting.Warm(target, 20);
        target.Confidence = recruiting.Trust;
        int washedAlone = recruiting.Wash(target, 20);

        target.Confidence = 0;
        target.Brainwash = 0;
        housemate.IsFollower = true;
        int vouched = recruiting.Warm(target, 20);
        target.Confidence = recruiting.Trust;

        vouched.ShouldBeGreaterThan(alone);
        recruiting.Wash(target, 20).ShouldBeGreaterThan(washedAlone);
    }

    [Test]
    public void ANewFollowerNamesTwoOfThoseCloseToThem()
    {
        List<Person> strangers = [.. circles.Of(target).Where(other => !other.Known)];

        rig.Get<IFlock>().Join(target);

        strangers.Count(other => other.Known).ShouldBe(Math.Min(2, strangers.Count));
        strangers[0].Known.ShouldBeTrue();
        rig.State.Journal[^1].Text.ShouldContain($"{target.Name} tells you about {strangers[0].Name}");
    }

    [Test]
    public void ThereIsNothingToTellWhenEveryoneIsKnown()
    {
        foreach (Person other in circles.Of(target))
        {
            other.Known = true;
        }

        int lines = rig.State.Journal.Count;

        circles.Introduce(target);

        rig.State.Journal.Count.ShouldBe(lines);
    }
}
