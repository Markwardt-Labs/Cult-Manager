namespace Markwardt.CultManager;

/// <summary>
/// Tests for the followers the prophet calls to his side.
/// </summary>
internal sealed class EntourageTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private List<Person> followers = null!;
    private IEntourage entourage = null!;

    /// <summary>
    /// Sets up a cult of a few, in the middle of a morning.
    /// </summary>
    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        rig.State.NextHappening = 1e12;
        rig.Cult.ReputationLevel = 9;
        rig.Cult.SanctumLevel = 3;
        followers = [.. rig.State.People.Where(person => person.Role == Role.Student).Take(4)];
        foreach (Person person in followers)
        {
            rig.Get<IFlock>().Join(person);
        }

        rig.State.Minutes = (2 * 1440) + (10 * 60);
        entourage = rig.Get<IEntourage>();
        followers.ForEach(follower => (follower.At, follower.Goal, follower.Rises) = (-1, -1, 7 * 60));
        Person prophet = rig.State.Prophet;
        foreach (Person follower in followers)
        {
            follower.Position = prophet.Position;
            follower.Path.Clear();
        }
    }

    /// <summary>
    /// Whoever is called keeps behind the prophet as he walks across town.
    /// </summary>
    [Test]
    public void CalledFollowersWalkWithTheProphetAsAGroup()
    {
        Person prophet = rig.State.Prophet;
        entourage.Call();
        entourage.Count.ShouldBe(followers.Count);

        Vector2 far = rig.Session.Town.Nearest(rig.Session.Town.First(SiteKind.TownSquare).Center + new Vector2(0, 12));
        rig.Get<ITownLife>().Send(prophet, far, Activity.Waiting);
        rig.Run(60);

        prophet.IsMoving.ShouldBeFalse();
        prophet.Position.DistanceTo(far).ShouldBeLessThan(1f);
        followers.ShouldAllBe(follower => follower.Position.DistanceTo(prophet.Position) < 6f);
        followers.ShouldAllBe(follower => follower.Entourage);
        foreach ((Person one, int index) in followers.Select((one, index) => (one, index)))
        {
            one.Position.DistanceTo(prophet.Position).ShouldBeGreaterThan(0.6f);
            followers.Skip(index + 1).ShouldAllBe(other => other.Position.DistanceTo(one.Position) > 0.6f);
        }
    }

    /// <summary>
    /// Where the prophet goes in, they go in.
    /// </summary>
    [Test]
    public void TheyFollowTheProphetIntoABuilding()
    {
        Person prophet = rig.State.Prophet;
        Site diner = rig.Session.Town.First(SiteKind.Diner);
        entourage.Call();

        rig.Get<ITownLife>().Send(prophet, diner.Id, Activity.Waiting);
        rig.Run(120);

        prophet.At.ShouldBe(diner.Id);
        followers.ShouldAllBe(follower => follower.At == diner.Id);
    }

    /// <summary>
    /// Sent home, they take up their own lives again, and the routine sends them somewhere of its own.
    /// </summary>
    [Test]
    public void DismissedFollowersGoBackToTheirOwnAffairs()
    {
        entourage.Call();
        entourage.Dismiss();

        entourage.Count.ShouldBe(0);
        followers.ShouldAllBe(follower => !follower.Entourage);
    }

    /// <summary>
    /// Nobody at a duty, off on a mission or in bed is called away.
    /// </summary>
    [Test]
    public void OnlyThoseWhoAreFreeAreCalled()
    {
        followers[0].Doing = DutyKind.Beg;
        followers[1].Mission = 1;
        entourage.Callable.ShouldBe(followers.Count - 2);

        entourage.Call();

        entourage.Count.ShouldBe(followers.Count - 2);
        followers[0].Entourage.ShouldBeFalse();
        followers[1].Entourage.ShouldBeFalse();
    }

    /// <summary>
    /// A follower given a duty leaves the group for it, and at night they all go to bed.
    /// </summary>
    [Test]
    public void ADutyOrBedtimeTakesThemFromTheGroup()
    {
        entourage.Call();
        followers[0].Doing = DutyKind.Beg;
        entourage.Update(0.1);
        followers[0].Entourage.ShouldBeFalse();

        ITimetable timetable = rig.Get<ITimetable>();
        Person sleeper = followers[1];
        double night = Enumerable.Range(0, 48).Select(half => (2 * 1440) + (half * 30.0)).First(minutes => timetable.Asleep(sleeper, minutes));
        rig.State.Minutes = night;
        entourage.Update(0.1);

        sleeper.Entourage.ShouldBeFalse();
    }
}
