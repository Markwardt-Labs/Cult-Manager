namespace Markwardt.CultManager;

/// <summary>
/// Tests for journeys between the valley and the city.
/// </summary>
internal sealed class TravelTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private List<Person> followers = null!;
    private ITravel travel = null!;

    /// <summary>
    /// Sets up a taken valley with four followers at the prophet's side.
    /// </summary>
    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        rig.Cult.ReputationLevel = 13;
        rig.Cult.SanctumLevel = 3;
        rig.Cult.Funds = 5000;
        followers = [.. rig.State.People.Where(person => person.Role == Role.Student).Take(4)];
        foreach (Person person in followers)
        {
            rig.Get<IFlock>().Join(person);
            person.Entourage = true;
            person.Rank = Rank.Acolyte;
            person.Skills = [4, 3, 2, 1];
        }

        rig.State.Minutes = (2 * 1440) + (10 * 60);
        travel = rig.Get<ITravel>();
    }

    /// <summary>
    /// The roads stay shut until the town is taken, which is a level of the climb like any other.
    /// </summary>
    [Test]
    public void TheRoadsOpenWhenTheValleyIsTaken()
    {
        rig.Cult.ReputationLevel = 12;
        travel.Open.ShouldBeFalse();
        travel.Refusal(Destination.City).ShouldNotBeNull();
        travel.ViewRefusal(Destination.City).ShouldNotBeNull();
        rig.Cult.ReputationLevel = 13;
        travel.Open.ShouldBeTrue();
        travel.Refusal(Destination.City).ShouldBeNull();
        travel.Refusal(Destination.PineValley).ShouldNotBeNull();
    }

    /// <summary>
    /// The city is a much bigger place with many more people, and the party arrives in it.
    /// </summary>
    [Test]
    public void TheCityIsLargerAndThePartyArrives()
    {
        int valleyPeople = rig.State.People.Count;
        TownMap valley = rig.Session.Town;
        double before = rig.State.Minutes;
        travel.Go(Destination.City);

        GameState city = rig.State;
        city.Locale.ShouldBe(Locale.City);
        city.Minutes.ShouldBeGreaterThan(before + 300);
        (rig.Session.Town.Playable.Width * rig.Session.Town.Playable.Height).ShouldBeGreaterThan(2 * valley.Width * valley.Height);
        city.People.Count.ShouldBeGreaterThan(2 * valleyPeople);
        city.Followers.Count().ShouldBe(4);
        city.Followers.ShouldAllBe(person => person.Entourage && person.Skills[0] == 4);
        city.Elsewhere.Single().Locale.ShouldBe(Locale.Valley);
        city.Elsewhere.Single().Followers.ShouldBeEmpty();
        rig.Cult.Funds.ShouldBe(5000);
        rig.Cult.ReputationLevel.ShouldBe(13);
        rig.Cult.SanctumLevel.ShouldBe(0);
        city.Conquest.Districts.Count.ShouldBe(9);
        city.Prophet.Position.DistanceTo(rig.Session.Town.Base(rig.Cult.SanctumLevel).Entrance.Center).ShouldBeLessThan(1f);
    }

    /// <summary>
    /// Going home brings the same followers back, with what they learned.
    /// </summary>
    [Test]
    public void TheSameFollowersComeHomeWithWhatTheyLearned()
    {
        travel.Go(Destination.City);
        rig.Run(120);
        foreach (Person person in rig.State.Followers)
        {
            person.Skills = [5, 3, 2, 1];
        }

        rig.Cult.Funds += 100;
        travel.Go(Destination.PineValley);

        rig.State.Locale.ShouldBe(Locale.Valley);
        rig.State.Followers.Count().ShouldBe(4);
        rig.State.Followers.ShouldAllBe(person => person.Skills[0] == 5 && !person.Away);
        rig.State.Followers.Select(person => person.Id).ShouldBe(followers.Select(person => person.Id), true);
        rig.Cult.Funds.ShouldBe(5100);
        rig.State.Elsewhere.Single().Locale.ShouldBe(Locale.City);
        rig.Run(60);
    }

    /// <summary>
    /// A game saved in the city keeps the valley it left, and both come back as they were.
    /// </summary>
    [Test]
    public void TheCityAndTheValleyAreSavedTogether()
    {
        travel.Go(Destination.City);
        rig.State.Cult.Reputation = 12;
        rig.Get<IGameSession>().State.Conquest.Rivals[0].Known = true;
        JsonSerializerOptions format = new() { Converters = { new JsonStringEnumConverter() } };
        GameState loaded = JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(rig.State, format), format)!;

        loaded.Locale.ShouldBe(Locale.City);
        loaded.Cult.Reputation.ShouldBe(12);
        loaded.Conquest.Rivals[0].Known.ShouldBeTrue();
        loaded.Elsewhere.Single().Locale.ShouldBe(Locale.Valley);
        loaded.Elsewhere.Single().People.Count.ShouldBe(rig.State.Elsewhere.Single().People.Count);
        loaded.Followers.Count().ShouldBe(4);
        rig.Session.Restore(loaded);
        rig.Session.Town.Quarters.Count.ShouldBe(9);
        rig.Run(30);
    }

    /// <summary>
    /// Only Acolytes and High Priests go along with the prophet, however many are at his side.
    /// </summary>
    [Test]
    public void OnlyThePromotedTravelWithTheProphet()
    {
        followers[0].Rank = Rank.Follower;
        followers[1].Rank = Rank.HighPriest;
        travel.Party.ShouldBe(3);

        travel.Go(Destination.City);

        rig.State.Followers.Select(person => person.Twin).Order().ShouldBe([followers[1].Id, followers[2].Id, followers[3].Id]);
        rig.State.Elsewhere.Single().Followers.Select(person => person.Id).ShouldBe([followers[0].Id]);
    }

    /// <summary>
    /// Looking at a place sends nobody there: the prophet and the faithful stay where they are, and the city can be looked at before anybody goes.
    /// </summary>
    [Test]
    public void LookingAtAPlaceAndGoingToItAreSeparate()
    {
        travel.ViewRefusal(Destination.City).ShouldBeNull();
        travel.View(Destination.City);

        rig.State.Locale.ShouldBe(Locale.City);
        rig.State.Prophet.Away.ShouldBeTrue();
        rig.State.Prophet.Gone.ShouldBeTrue();
        rig.State.Followers.ShouldBeEmpty();
        travel.Present(Destination.PineValley).ShouldBeTrue();
        travel.Present(Destination.City).ShouldBeFalse();
        travel.Refusal(Destination.City).ShouldBeNull();
        rig.Get<ICrowds>().Visible(rig.State.Prophet).ShouldBeFalse();
        rig.Run(1440);

        travel.View(Destination.PineValley);

        rig.State.Locale.ShouldBe(Locale.Valley);
        rig.State.Prophet.Away.ShouldBeFalse();
        rig.State.Followers.Count().ShouldBe(4);
        travel.ViewRefusal(Destination.PineValley).ShouldNotBeNull();
    }

    /// <summary>
    /// Sending the prophet to the place being looked at brings him and his party into it without changing the view.
    /// </summary>
    [Test]
    public void TheProphetCanBeSentToThePlaceLookedAt()
    {
        rig.Cult.Reputation = 0;
        travel.View(Destination.City);
        rig.State.Cult.Reputation.ShouldBe(0);

        travel.Go(Destination.City);

        rig.State.Locale.ShouldBe(Locale.City);
        rig.State.Prophet.Away.ShouldBeFalse();
        rig.State.Followers.Count().ShouldBe(4);
        rig.State.Elsewhere.Single().Prophet.Away.ShouldBeTrue();
        travel.Present(Destination.City).ShouldBeTrue();
        travel.Present(Destination.PineValley).ShouldBeFalse();
        rig.State.Cult.Reputation.ShouldBe(60);
        rig.Run(60);
    }

    /// <summary>
    /// There is one home, in the valley: the city has none, and what is fitted to the valley's stays there.
    /// </summary>
    [Test]
    public void TheCultHasOneHomeInTheValley()
    {
        rig.Cult.Upgrades.Add(Upgrade.Pantry);
        IHeadquarters headquarters = rig.Get<IHeadquarters>();
        IUnlocks unlocks = rig.Get<IUnlocks>();
        unlocks.Has(Feature.Home).ShouldBeTrue();
        unlocks.Has(Feature.City).ShouldBeFalse();

        travel.Go(Destination.City);

        rig.Cult.SanctumLevel.ShouldBe(0);
        rig.Cult.Upgrades.ShouldBeEmpty();
        headquarters.ExpandRefusal().ShouldNotBeNull();
        headquarters.FitRefusal(Upgrade.PrintingPress).ShouldNotBeNull();
        unlocks.Has(Feature.Home).ShouldBeFalse();
        unlocks.Has(Feature.City).ShouldBeTrue();
        rig.Get<IFlock>().Capacity.ShouldBeGreaterThanOrEqualTo(4);

        travel.Go(Destination.PineValley);

        rig.Cult.SanctumLevel.ShouldBe(3);
        rig.Cult.Upgrades.ShouldBe([Upgrade.Pantry]);
        unlocks.Has(Feature.Home).ShouldBeTrue();
    }
}
