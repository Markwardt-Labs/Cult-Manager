namespace Markwardt.CultManager;

internal sealed class ChronicleTests(Node testScene) : TestClass(testScene)
{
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
    public void TheSmallerDeedsAreTalliedToo()
    {
        GameRig rig = new();
        rig.Cult.Tally(Counter.Begs);
        rig.Cult.Tally(Counter.Gifts);
        rig.Cult.Tally(Counter.Happenings);
        rig.Cult.Relics.Add(Enum.GetValues<Relic>()[0]);

        string words = rig.Get<IChronicle>().Words;

        words.ShouldContain("Hours of begging: 1");
        words.ShouldContain("Gifts given: 1");
        words.ShouldContain("Strange callers answered: 1");
        words.ShouldContain("Relics taken: 1");
        words.ShouldNotContain("Pamphlet runs");
    }

    [Test]
    public void TheLaterDeedsAreTalliedToo()
    {
        GameRig rig = new();
        rig.Cult.Tally(Counter.Rituals);
        rig.Cult.Tally(Counter.Hexes);
        rig.Cult.Tally(Counter.Hexes);
        rig.Cult.DarkLevel = 3;
        rig.Cult.Billboards.Add(rig.Session.Town.First(SiteKind.Billboard).Id);

        string words = rig.Get<IChronicle>().Words;

        words.ShouldContain("Midnight rites: 1");
        words.ShouldContain("Curses laid: 2");
        words.ShouldContain("Depths of dark magic: 3");
        words.ShouldContain("Billboards raised: 1");
        words.ShouldNotContain("Precincts stormed");
    }

    [Test]
    public void TheTownIsTakenInTheWayItWasTaken()
    {
        GameRig rig = new();
        IChronicle chronicle = rig.Get<IChronicle>();

        chronicle.Conquest.ShouldContain("square filled");

        rig.Cult.ElectionWon = true;
        chronicle.Conquest.ShouldContain("new mayor");

        rig.Cult.Tally(Counter.FinalRites);
        chronicle.Conquest.ShouldContain("opened its eye");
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
