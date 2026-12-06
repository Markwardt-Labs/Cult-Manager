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
        rig.State.Finished = true;
        rig.Cult.ReputationLevel = 12;
        rig.Cult.SanctumLevel = 3;
        rig.Cult.Funds = 5000;
        followers = [.. rig.State.People.Where(person => person.Role == Role.Student).Take(4)];
        foreach (Person person in followers)
        {
            rig.Get<IFlock>().Join(person);
            person.Entourage = true;
            person.Skills = [4, 3, 2, 1];
        }

        rig.State.Minutes = (2 * 1440) + (10 * 60);
        travel = rig.Get<ITravel>();
    }

    /// <summary>
    /// The roads stay shut until the valley is taken.
    /// </summary>
    [Test]
    public void TheRoadsOpenWhenTheValleyIsTaken()
    {
        rig.State.Finished = false;
        travel.Open.ShouldBeFalse();
        travel.Refusal(Destination.City).ShouldNotBeNull();
        rig.State.Finished = true;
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
        rig.Cult.CityLevel.ShouldBe(1);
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
        rig.State.Finished.ShouldBeTrue();
        rig.Run(60);
    }

    /// <summary>
    /// A game saved in the city keeps the valley it left, and both come back as they were.
    /// </summary>
    [Test]
    public void TheCityAndTheValleyAreSavedTogether()
    {
        travel.Go(Destination.City);
        rig.State.Cult.CityPoints = 12;
        rig.Get<IGameSession>().State.Conquest.Rivals[0].Known = true;
        JsonSerializerOptions format = new() { Converters = { new JsonStringEnumConverter() } };
        GameState loaded = JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(rig.State, format), format)!;

        loaded.Locale.ShouldBe(Locale.City);
        loaded.Cult.CityPoints.ShouldBe(12);
        loaded.Conquest.Rivals[0].Known.ShouldBeTrue();
        loaded.Elsewhere.Single().Locale.ShouldBe(Locale.Valley);
        loaded.Elsewhere.Single().People.Count.ShouldBe(rig.State.Elsewhere.Single().People.Count);
        loaded.Followers.Count().ShouldBe(4);
        rig.Session.Restore(loaded);
        rig.Session.Town.Quarters.Count.ShouldBe(9);
        rig.Run(30);
    }
}
