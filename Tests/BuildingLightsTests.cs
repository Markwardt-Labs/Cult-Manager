namespace Markwardt.CultManager;

/// <summary>
/// Tests for which buildings have their lights on.
/// </summary>
internal sealed class BuildingLightsTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IBuildingLights lights = null!;

    /// <summary>
    /// Sets up a town at ten at night.
    /// </summary>
    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        lights = rig.Get<IBuildingLights>();
        rig.State.Minutes = (rig.State.Day * 1440) + (22 * 60);
        foreach (Person person in rig.State.People)
        {
            person.At = -1;
        }
    }

    /// <summary>
    /// A shop is lit while its doors are open and dark when they are shut, whoever is in it.
    /// </summary>
    [Test]
    public void BusinessesAreLitOnlyWhileOpen()
    {
        Site club = rig.Session.Town.First(SiteKind.Nightclub);
        Site office = rig.Session.Town.First(SiteKind.PostOffice);
        club.Type.OpenAt(22).ShouldBeTrue();
        office.Type.OpenAt(22).ShouldBeFalse();
        lights.IsLit(club).ShouldBeTrue();
        lights.IsLit(office).ShouldBeFalse();
        lights.Lit().ShouldContain(club.Id);
        lights.Lit().ShouldNotContain(office.Id);
    }

    /// <summary>
    /// A home is lit while somebody is in it who is awake, and dark when everybody there sleeps.
    /// </summary>
    [Test]
    public void HomesAreLitOnlyWhileSomebodyAwakeIsIn()
    {
        Site home = rig.Session.Town.First(SiteKind.House1);
        lights.IsLit(home).ShouldBeFalse();
        Person resident = rig.State.People.First(person => !person.Gone);
        (resident.At, resident.Activity) = (home.Id, Activity.Sleeping);
        lights.IsLit(home).ShouldBeFalse();
        resident.Activity = Activity.Relaxing;
        lights.IsLit(home).ShouldBeTrue();
    }

    /// <summary>
    /// Only a nightclub that is open holds a party.
    /// </summary>
    [Test]
    public void TheClubPartiesWhileItIsOpen()
    {
        Site club = rig.Session.Town.First(SiteKind.Nightclub);
        lights.Partying(club).ShouldBeTrue();
        lights.Partying(rig.Session.Town.First(SiteKind.Diner)).ShouldBeFalse();
        rig.State.Minutes = (rig.State.Day * 1440) + (12 * 60);
        lights.Partying(club).ShouldBeFalse();
    }
}
