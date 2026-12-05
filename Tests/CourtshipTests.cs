namespace Markwardt.CultManager;

internal sealed class CourtshipTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private ICourtship courtship = null!;
    private Person prophet = null!;
    private Person acolyte = null!;
    private HashSet<int> taken = null!;

    [Setup]
    public void Setup()
    {
        // Nine in the morning with money to treat people and room for them.
        rig = new GameRig();
        taken = [];
        courtship = rig.Get<ICourtship>();
        prophet = rig.State.Prophet;
        rig.Cult.ReputationLevel = 5;
        rig.Cult.SanctumLevel = 3;
        rig.Cult.Money = 300;
        rig.State.Minutes = 9 * 60;
        rig.State.NextHappening = 1e12;
        // Only somebody raised can work down a list.
        acolyte = Follower();
        acolyte.Rank = Rank.Acolyte;
        acolyte.Skills[(int)Skill.Charm] = 5;
    }

    [Test]
    public void ThereIsNoListUntilSomebodyIsRaised()
    {
        Person subject = Drifter();
        acolyte.Rank = Rank.Follower;

        courtship.Open.ShouldBeFalse();
        courtship.Refusal(subject).ShouldBe("Nobody of yours can work down a list yet.");
        courtship.Add(subject);
        rig.Cult.Listed.ShouldBeEmpty();

        acolyte.Rank = Rank.Acolyte;
        courtship.Add(subject);
        courtship.Begin(acolyte).ShouldBeNull();
        rig.Get<IFlock>().Lose(acolyte, "Gone.");
        courtship.Update();

        rig.Cult.Listed.ShouldBeEmpty();
        acolyte.Rounds.ShouldBeFalse();
    }

    [Test]
    public void AStrangerCannotBeListed()
    {
        Person stranger = Drifter();
        stranger.Known = false;

        courtship.Add(stranger);

        rig.Cult.Listed.ShouldBeEmpty();
    }

    [Test]
    public void TheListTakesPeopleAllTheWayToJoining()
    {
        Person first = Drifter();
        (first.Known, first.Confidence, first.Brainwash) = (true, 100, 90);
        Person second = Drifter();
        (second.Known, second.Confidence, second.Brainwash) = (true, 92, 90);
        courtship.Add(first);
        courtship.Add(second);

        courtship.Begin(acolyte).ShouldBeNull();
        acolyte.Doing.ShouldBe(DutyKind.Rite);
        rig.Run(12 * 60);

        (first.IsFollower, second.IsFollower).ShouldBe((true, true));
        courtship.Listed.ShouldBeEmpty();
        rig.Cult.Listed.ShouldBeEmpty();
        // Back to filling their time, with nothing more to go round.
        acolyte.Rounds.ShouldBeFalse();
        acolyte.Doing.ShouldBe(DutyKind.Beg);
        rig.State.Journal.ShouldContain(entry => entry.Text == $"{acolyte.Name} finds nobody left on the list.");
    }

    [Test]
    public void SomebodyWhoCannotBeHadIsPassedOverAndTheTimeBetweenVisitsIsFilled()
    {
        // Somebody at work is sought all the same: their hours only change what is seen.
        Person busy = Drifter();
        (busy.Rises, busy.ShiftStart, busy.ShiftMinutes) = (6 * 60, 8 * 60, 600);
        Person free = Drifter();
        courtship.Add(busy);
        courtship.Add(free);
        rig.Get<IDuties>().Assign(acolyte, DutyKind.Dig).ShouldBeNull();

        courtship.Begin(acolyte).ShouldBeNull();

        acolyte.Subject.ShouldBe(busy.Id);

        rig.Get<IFlock>().Hurt(busy, 48);
        rig.Get<IFlock>().Jail(free, 1);
        courtship.Update();

        acolyte.Doing.ShouldBe(DutyKind.Dig);
        acolyte.Rounds.ShouldBeTrue();
        courtship.Words(acolyte).ShouldBe("Working down the list: nobody on it can be seen just now. Between visits: searching the trash.");

        free.JailedUntil = 0;
        courtship.Update();

        acolyte.Doing.ShouldBe(DutyKind.Befriend);
        acolyte.Subject.ShouldBe(free.Id);
    }

    [Test]
    public void TreatsAreOnlyBroughtOutWhenTheMoneyCanBeSpared()
    {
        Person hungry = Drifter(Need.Meal);
        (hungry.Known, hungry.Confidence) = (true, 10);
        courtship.Add(hungry);
        rig.Cult.Money = 0;

        courtship.Begin(acolyte).ShouldBeNull();
        acolyte.Approach.ShouldBe(Approach.Talk);

        rig.Get<IDuties>().Stop(acolyte);
        rig.Cult.Money = 300;
        courtship.Begin(acolyte).ShouldBeNull();

        acolyte.Approach.ShouldBe(Approach.Meal);
    }

    [Test]
    public void WhoeverLacksCompanyIsTalkedToWhateverIsInThePurse()
    {
        Person lonely = Drifter(Need.Company);
        (lonely.Known, lonely.Confidence) = (true, 10);
        courtship.Add(lonely);

        courtship.Begin(acolyte).ShouldBeNull();

        acolyte.Approach.ShouldBe(Approach.Talk);
    }

    [Test]
    public void AnOrderGivenByHandEndsTheRounds()
    {
        courtship.Add(Drifter());
        courtship.Begin(acolyte).ShouldBeNull();

        rig.Get<IDuties>().Assign(acolyte, DutyKind.Beg).ShouldBeNull();
        courtship.Update();

        acolyte.Rounds.ShouldBeFalse();
        acolyte.Doing.ShouldBe(DutyKind.Beg);

        // Even an order for the very thing they are about.
        courtship.Begin(acolyte).ShouldBeNull();
        rig.Get<IDuties>().Assign(acolyte, acolyte.Doing!.Value, acolyte.Subject, acolyte.Approach).ShouldBeNull();

        acolyte.Rounds.ShouldBeFalse();
    }

    [Test]
    public void TheHexedAreLeftInBedWhileTheRestAreSeenTo()
    {
        Person first = Drifter();
        Person second = Drifter();
        courtship.Add(first);
        courtship.Add(second);
        courtship.Begin(acolyte).ShouldBeNull();

        rig.Get<IFlock>().Hurt(first, 48);
        courtship.Update();

        acolyte.Subject.ShouldBe(second.Id);
        courtship.Standing(first).ShouldBe("They are laid up.");
        rig.Get<IDuties>().Refusal(acolyte, DutyKind.Befriend, first.Id).ShouldBe("They are laid up.");
    }

    [Test]
    public void ARecruiterLockedUpLeavesTheirVisitToAnother()
    {
        Person other = Follower();
        other.Rank = Rank.Acolyte;
        Person subject = Drifter();
        courtship.Add(subject);
        courtship.Begin(acolyte).ShouldBeNull();

        rig.Get<IFlock>().Jail(acolyte, 1);
        courtship.Update();
        courtship.Begin(other).ShouldBeNull();

        acolyte.Rounds.ShouldBeTrue();
        courtship.Words(acolyte).ShouldBe("Will go on down the list once free.");
        other.Subject.ShouldBe(subject.Id);
    }

    [Test]
    public void WhoeverIsTakenOffTheListIsStillSeenToThisOnce()
    {
        Person subject = Drifter();
        courtship.Add(subject);
        courtship.Begin(acolyte).ShouldBeNull();

        courtship.Remove(subject);
        courtship.Update();

        (acolyte.Rounds, acolyte.Subject).ShouldBe((true, subject.Id));

        rig.Get<IDuties>().Conclude(acolyte);
        courtship.Update();

        acolyte.Rounds.ShouldBeFalse();
    }

    [Test]
    public void TheOrderOfTheListCanBeChanged()
    {
        Person first = Drifter();
        Person second = Drifter();
        Person third = Drifter();
        courtship.Add(first);
        courtship.Add(second);
        courtship.Add(third);

        courtship.Move(third, -1);
        courtship.Move(first, 1);
        courtship.Move(second, 1);

        courtship.Listed.ShouldBe([third, first, second]);
    }

    [Test]
    public void TheProphetNeverWorksTheListAndNoTwoOfTheTrustedSeeTheSamePerson()
    {
        Person first = Drifter();
        Person second = Drifter();
        Person follower = Follower();
        courtship.RoundsRefusal(acolyte).ShouldBe("The list is empty.");
        courtship.Add(first);
        courtship.Add(second);
        courtship.Add(follower);

        courtship.Listed.ShouldBe([first, second]);
        courtship.Begin(prophet).ShouldBe("You win people over yourself, one at a time.");
        prophet.Rounds.ShouldBeFalse();
        courtship.RoundsRefusal(follower).ShouldBe("Only you can win people over, until followers can be raised.");

        follower.Rank = Rank.Acolyte;
        courtship.Begin(acolyte).ShouldBeNull();
        courtship.Begin(follower).ShouldBeNull();

        new[] { acolyte.Subject, follower.Subject }.ShouldBe([first.Id, second.Id]);
        rig.Get<IDuties>().Idle.ShouldBe(0);
    }

    private Person Follower()
    {
        Person person = rig.State.People.First(person => person.Role == Role.Student && !person.IsFollower);
        rig.Get<IFlock>().Join(person);
        return person;
    }

    // Free all day, and nobody the cult knows yet.
    private Person Drifter(Need? need = null)
    {
        INeeds needs = rig.Get<INeeds>();
        Person person = rig.State.People.First(person => person.Role == Role.Drifter && !person.IsFollower && !taken.Contains(person.Id) && (need is null || needs.Of(person) == need));
        taken.Add(person.Id);
        (person.Rises, person.ShiftMinutes, person.Susceptibility, person.Known) = (7 * 60, 0, 1.3, true);
        return person;
    }
}
