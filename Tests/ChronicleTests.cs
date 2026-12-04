namespace Markwardt.CultManager;

internal sealed class ChronicleTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void ANewCultHasOnlyItsDays()
        => new GameRig().Get<IChronicle>().Words.ShouldBe("Days in the valley: 1");

    [Test]
    public void ComingsGoingsAndArrestsAreTallied()
    {
        GameRig rig = new();
        IFlock flock = rig.Get<IFlock>();
        List<Person> drifters = [.. rig.State.People.Where(person => person.Role == Role.Drifter).Take(3)];
        foreach (Person person in drifters)
        {
            flock.Join(person);
        }

        flock.Jail(drifters[0], 1);
        flock.Lose(drifters[1], "Gone home.");

        string words = rig.Get<IChronicle>().Words;

        words.ShouldContain("Joined the faithful: 3");
        words.ShouldContain("Left or were cast out: 1");
        words.ShouldContain("Arrests suffered: 1");
        words.ShouldNotContain("Given to the dark");
    }

    [Test]
    public void AnOlderSaveStillCountsThoseWhoAreHereAndThoseGivenUp()
    {
        GameRig rig = new();
        rig.State.People[1].IsFollower = true;
        rig.State.People[2].Gone = true;

        string words = rig.Get<IChronicle>().Words;

        words.ShouldContain("Joined the faithful: 2");
        words.ShouldContain("Given to the dark: 1");
    }
}
