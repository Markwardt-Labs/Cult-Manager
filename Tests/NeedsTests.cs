namespace Markwardt.CultManager;

internal sealed class NeedsTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private INeeds needs = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        needs = rig.Get<INeeds>();
        // A home grand enough that anybody will listen.
        rig.Cult.SanctumLevel = 6;
        rig.Cult.Stage = 8;
    }

    [Test]
    public void ANeedIsTheSameEveryTimeAndVariesBetweenPeople()
    {
        List<Need> first = [.. rig.State.People.Skip(1).Select(needs.Of)];

        rig.State.People.Skip(1).Select(needs.Of).ShouldBe(first);
        new GameRig().Get<INeeds>().Of(rig.State.People[5]).ShouldBe(first[4]);
        first.Distinct().Count().ShouldBe(5);
    }

    [Test]
    public void TheFirstProspectsLackOnlyWhatCanSoonBeGiven()
        => rig.State.People.Where(person => person.Role == Role.Drifter).ShouldAllBe(person => needs.Of(person) == Need.Meal || needs.Of(person) == Need.Warmth || needs.Of(person) == Need.Company);

    [Test]
    public void OnlyTheMatchingApproachGoesFurther()
    {
        Person hungry = Lacking(Need.Meal);

        needs.Boost(hungry, Approach.Meal).ShouldBe(1.5);
        needs.Boost(hungry, Approach.Coffee).ShouldBe(1);
        needs.Meets(Lacking(Need.Keepsake), Approach.Lavish).ShouldBeTrue();
        needs.Devotion(Lacking(Need.Meaning)).ShouldBe(1.5);
        needs.Devotion(hungry).ShouldBe(1);
        needs.Boost(Lacking(Need.Warmth), Approach.Coffee).ShouldBe(2.5);
    }

    [Test]
    public void SmallTalkReachesFurtherWithTheLonely()
    {
        Person lonely = Lacking(Need.Company);
        int usual = rig.Get<IRecruiting>().SmallTalk;

        needs.Chatter(lonely).ShouldBe(usual + 15);
        needs.Chatter(Lacking(Need.Meal)).ShouldBe(usual);

        lonely.Known = true;
        lonely.Confidence = usual;
        rig.Get<IDuties>().Refusal(rig.State.Prophet, DutyKind.Befriend, lonely.Id).ShouldBeNull();
    }

    [Test]
    public void NothingIsSaidUntilSomethingCanBeDoneAboutIt()
    {
        Person hungry = Lacking(Need.Meal);
        rig.Cult.Stage = 2;
        needs.Read(hungry).ShouldBeNull();

        rig.Cult.Stage = 3;
        needs.Read(hungry)!.Short.ShouldBe("Needs a meal");
        needs.Read(Lacking(Need.Keepsake)).ShouldBeNull();
        rig.Cult.Stage = 8;
        needs.Read(Lacking(Need.Keepsake)).ShouldNotBeNull();
    }

    [Test]
    public void ATreatThatMeetsTheNeedWinsMoreTrust()
    {
        Person hungry = Lacking(Need.Meal);
        hungry.Susceptibility = 1;
        double meal = Given(Approach.Meal, hungry);
        double coffee = Given(Approach.Coffee, hungry);

        // A meal is worth 16 to a coffee's 10, and half as much again to somebody who needs one.
        (meal / coffee).ShouldBe(2.4, 0.01);
    }

    [Test]
    public void ACoffeeThatIsNeededBeatsAnOrdinaryMeal()
    {
        Person cold = Lacking(Need.Warmth);
        cold.Susceptibility = 1;

        Given(Approach.Coffee, cold).ShouldBeGreaterThan(Given(Approach.Meal, cold));
    }

    [Test]
    public void AVigilGoesFurtherWithThoseWhoSeekMeaning()
    {
        Person seeker = Lacking(Need.Meaning);
        seeker.Susceptibility = 1;
        seeker.Confidence = rig.Get<IRecruiting>().Trust;
        seeker.At = 0;
        rig.Get<IRecruiting>().Wash(seeker, 30);
        double usual = seeker.Brainwash;
        seeker.Brainwash = 0;

        rig.Get<IMissionOutcomes>().Apply(new Mission { Id = 1, Kind = MissionKind.Vigil, Site = 0, Members = [0], Guests = [seeker.Id] }, true);

        usual.ShouldBeGreaterThan(0);
        (seeker.Brainwash / usual).ShouldBe(1.5, 0.01);
    }

    // An hour of one approach, standing beside them.
    private double Given(Approach approach, Person to)
    {
        rig.Cult.Money = 500;
        to.Known = true;
        to.Confidence = 0;
        to.Path.Clear();
        Person prophet = rig.State.Prophet;
        prophet.Path.Clear();
        prophet.Position = to.Position;
        prophet.At = to.At;
        IDuties duties = rig.Get<IDuties>();
        duties.Assign(prophet, DutyKind.Befriend, to.Id, approach).ShouldBeNull();
        rig.Get<IDutyWork>().Update(60);
        duties.Stop(prophet);
        return to.Confidence;
    }

    private Person Lacking(Need need)
        => rig.State.People.Skip(1).First(person => !person.IsFollower && needs.Of(person) == need);
}
