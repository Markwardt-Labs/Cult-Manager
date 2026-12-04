namespace Markwardt.CultManager;

internal sealed class FlockTests(Node testScene) : TestClass(testScene)
{
    private GameState state = null!;
    private List<Cue> cues = null!;
    private Flock flock = null!;

    [Setup]
    public void Setup()
    {
        state = new GameState { People = [new Person { Id = 0, Name = "P", Role = Role.Prophet, Home = 0 }] };
        FakeSession session = new(state);
        Signals signals = new();
        cues = [];
        signals.Cued += cues.Add;
        flock = new Flock(session, new SanctumCatalog(), new Journal(session), signals);
    }

    [Test]
    public void ThePersuadedJoin()
    {
        Person person = Add(1);

        flock.Sway(person, 80);

        person.IsFollower.ShouldBeTrue();
        cues.ShouldBe([Cue.Join]);
    }

    [Test]
    public void AFullSanctumTakesNoMore()
    {
        for (int i = 1; i <= 6; i++)
        {
            flock.Sway(Add(i), 100);
        }

        Person late = Add(7);
        flock.Sway(late, 100);

        flock.Count.ShouldBe(6);
        late.IsFollower.ShouldBeFalse();
    }

    [Test]
    public void TheJailedAreNotFree()
    {
        Person person = Add(1);
        flock.Sway(person, 100);

        flock.Jail(person, 1);

        flock.Free(person).ShouldBeFalse();
        state.Minutes += 1441;
        flock.Free(person).ShouldBeTrue();
    }

    private Person Add(int id)
    {
        Person person = new() { Id = id, Name = $"Person {id}", Role = Role.Retiree, Home = 0, Susceptibility = 1 };
        state.People.Add(person);
        return person;
    }
}
