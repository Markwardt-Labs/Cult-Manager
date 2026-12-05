namespace Markwardt.CultManager;

internal sealed class CourtshipTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private ICourtship courtship = null!;
    private Person prophet = null!;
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

        courtship.Begin(prophet).ShouldBeNull();
        prophet.Doing.ShouldBe(DutyKind.Rite);
        rig.Run(12 * 60);

        (first.IsFollower, second.IsFollower).ShouldBe((true, true));
        courtship.Listed.ShouldBeEmpty();
        rig.Cult.Listed.ShouldBeEmpty();
        // Back to filling their time, with nothing more to go round.
        prophet.Rounds.ShouldBeFalse();
        prophet.Doing.ShouldBe(DutyKind.Beg);
        rig.State.Journal.ShouldContain(entry => entry.Text == "There is nobody left on your list.");
    }

    [Test]
    public void SomebodyAtWorkIsPassedOverAndTheTimeBetweenVisitsIsFilled()
    {
        Person busy = Drifter();
        (busy.Rises, busy.ShiftStart, busy.ShiftMinutes) = (6 * 60, 8 * 60, 600);
        Person free = Drifter();
        courtship.Add(busy);
        courtship.Add(free);
        rig.Get<IDuties>().Assign(prophet, DutyKind.Dig).ShouldBeNull();

        courtship.Begin(prophet).ShouldBeNull();

        prophet.Subject.ShouldBe(free.Id);
        courtship.Standing(busy).ShouldStartWith("They are at work until about");

        free.JailedUntil = rig.State.Minutes + 600;
        courtship.Update();

        prophet.Doing.ShouldBe(DutyKind.Dig);
        prophet.Rounds.ShouldBeTrue();
        courtship.Words(prophet).ShouldBe("Working down your list: nobody on it can be seen just now. Between visits: searching the trash.");

        // Home from work, they are sought out again.
        rig.State.Minutes = 19 * 60;
        courtship.Update();

        prophet.Doing.ShouldBe(DutyKind.Befriend);
        prophet.Subject.ShouldBe(busy.Id);
    }

    [Test]
    public void TreatsAreOnlyBroughtOutWhenTheMoneyCanBeSpared()
    {
        Person hungry = Drifter(Need.Meal);
        (hungry.Known, hungry.Confidence) = (true, 10);
        courtship.Add(hungry);
        rig.Cult.Money = 0;

        courtship.Begin(prophet).ShouldBeNull();
        prophet.Approach.ShouldBe(Approach.Talk);

        rig.Get<IDuties>().Stop(prophet);
        rig.Cult.Money = 300;
        courtship.Begin(prophet).ShouldBeNull();

        prophet.Approach.ShouldBe(Approach.Meal);
    }

    [Test]
    public void WhoeverLacksCompanyIsTalkedToWhateverIsInThePurse()
    {
        Person lonely = Drifter(Need.Company);
        (lonely.Known, lonely.Confidence) = (true, 10);
        courtship.Add(lonely);

        courtship.Begin(prophet).ShouldBeNull();

        prophet.Approach.ShouldBe(Approach.Talk);
    }

    [Test]
    public void AnOrderGivenByHandEndsTheRounds()
    {
        courtship.Add(Drifter());
        courtship.Begin(prophet).ShouldBeNull();

        rig.Get<IDuties>().Assign(prophet, DutyKind.Beg).ShouldBeNull();
        courtship.Update();

        prophet.Rounds.ShouldBeFalse();
        prophet.Doing.ShouldBe(DutyKind.Beg);

        // Even an order for the very thing they are about.
        courtship.Begin(prophet).ShouldBeNull();
        rig.Get<IDuties>().Assign(prophet, prophet.Doing!.Value, prophet.Subject, prophet.Approach).ShouldBeNull();

        prophet.Rounds.ShouldBeFalse();
    }

    [Test]
    public void TheHexedAreLeftInBedWhileTheRestAreSeenTo()
    {
        Person first = Drifter();
        Person second = Drifter();
        courtship.Add(first);
        courtship.Add(second);
        courtship.Begin(prophet).ShouldBeNull();

        rig.Get<IFlock>().Hurt(first, 48);
        courtship.Update();

        prophet.Subject.ShouldBe(second.Id);
        courtship.Standing(first).ShouldBe("They are laid up.");
        rig.Get<IDuties>().Refusal(prophet, DutyKind.Befriend, first.Id).ShouldBe("They are laid up.");
    }

    [Test]
    public void ARecruiterLockedUpLeavesTheirVisitToAnother()
    {
        Person follower = rig.State.People.First(person => person.Role == Role.Student);
        rig.Get<IFlock>().Join(follower);
        follower.Rank = Rank.Acolyte;
        Person subject = Drifter();
        courtship.Add(subject);
        courtship.Begin(follower).ShouldBeNull();

        rig.Get<IFlock>().Jail(follower, 1);
        courtship.Update();
        courtship.Begin(prophet).ShouldBeNull();

        follower.Rounds.ShouldBeTrue();
        courtship.Words(follower).ShouldBe("Will go on down the list once free.");
        prophet.Subject.ShouldBe(subject.Id);
    }

    [Test]
    public void WhoeverIsTakenOffTheListIsStillSeenToThisOnce()
    {
        Person subject = Drifter();
        courtship.Add(subject);
        courtship.Begin(prophet).ShouldBeNull();

        courtship.Remove(subject);
        courtship.Update();

        (prophet.Rounds, prophet.Subject).ShouldBe((true, subject.Id));

        rig.Get<IDuties>().Conclude(prophet);
        courtship.Update();

        prophet.Rounds.ShouldBeFalse();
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
    public void OnlyTheTrustedWorkDownTheListAndNeverTheSamePerson()
    {
        Person first = Drifter();
        Person second = Drifter();
        Person follower = rig.State.People.First(person => person.Role == Role.Student);
        rig.Get<IFlock>().Join(follower);
        courtship.RoundsRefusal(prophet).ShouldBe("Your list is empty.");
        courtship.Add(first);
        courtship.Add(second);
        courtship.Add(follower);

        courtship.Listed.ShouldBe([first, second]);
        courtship.RoundsRefusal(follower).ShouldBe("Only you can win people over, until followers can be raised.");

        follower.Rank = Rank.Acolyte;
        courtship.Begin(prophet).ShouldBeNull();
        courtship.Begin(follower).ShouldBeNull();

        new[] { prophet.Subject, follower.Subject }.ShouldBe([first.Id, second.Id]);
        rig.Get<IDuties>().Idle.ShouldBe(0);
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
