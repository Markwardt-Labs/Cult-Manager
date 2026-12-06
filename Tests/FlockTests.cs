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
        flock = new Flock(session, new SanctumCatalog(), new NewsFeed(), signals, new Reputation(session, new ReputationCatalog(), new SanctumCatalog(), signals));
    }

    [Test]
    public void JoiningMakesAFollower()
    {
        Person person = Add(1);

        flock.Join(person);

        person.IsFollower.ShouldBeTrue();
        person.Known.ShouldBeTrue();
        cues.ShouldBe([Cue.Join]);
    }

    [Test]
    public void LeavingIsSeenAndHeard()
    {
        Person person = Add(1);
        flock.Join(person);
        cues.Clear();

        flock.Lose(person, "Gone.");

        cues.ShouldBe([Cue.Failure]);
    }

    [Test]
    public void ABetterHomeHoldsMore()
    {
        flock.Capacity.ShouldBe(1);

        state.Cult.SanctumLevel = 3;

        flock.Capacity.ShouldBe(12);
    }

    [Test]
    public void TheJailedAreNotFree()
    {
        Person person = Add(1);
        flock.Join(person);

        flock.Jail(person, 1);

        flock.Free(person).ShouldBeFalse();
        state.Minutes += 1441;
        flock.Free(person).ShouldBeTrue();
    }

    [Test]
    public void ThoseWhoLeaveCanBeWonBack()
    {
        Person person = Add(1);
        flock.Join(person);
        person.Rank = Rank.Acolyte;

        flock.Lose(person, "Gone home.");

        person.IsFollower.ShouldBeFalse();
        person.Rank.ShouldBe(Rank.Follower);
        person.Brainwash.ShouldBe(0);
        person.Confidence.ShouldBe(40);
    }

    [Test]
    public void SkillsGrowNoFurtherThanTheMastery()
    {
        Person person = Add(1);
        flock.Join(person);
        person.Skills[(int)Skill.Charm] = flock.Mastery;
        person.Experience = 2;

        flock.Train(person, Skill.Charm);

        person.Level(Skill.Charm).ShouldBe(flock.Mastery);
    }

    [Test]
    public void TheInfirmaryMendsTheFaithfulFasterAndTheSafehouseShortensTheirArrests()
    {
        Person follower = Add(1);
        flock.Join(follower);
        Person stranger = Add(2);

        flock.Hurt(follower, 10);
        double plain = follower.HurtUntil - state.Minutes;
        state.Cult.Upgrades.Add(Upgrade.Infirmary);
        flock.Hurt(follower, 10);
        flock.Hurt(stranger, 10);

        (follower.HurtUntil - state.Minutes).ShouldBe(plain / 4);
        (stranger.HurtUntil - state.Minutes).ShouldBe(plain);

        flock.Jail(follower, 2);
        double full = follower.JailedUntil - state.Minutes;
        state.Cult.Upgrades.Add(Upgrade.Safehouse);
        flock.Jail(follower, 2);

        (follower.JailedUntil - state.Minutes).ShouldBe(full / 2);
    }

    private Person Add(int id)
    {
        Person person = new() { Id = id, Name = $"Person {id}", Role = Role.Retiree, Home = 0, Susceptibility = 1 };
        state.People.Add(person);
        return person;
    }
}
