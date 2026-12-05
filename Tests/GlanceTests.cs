namespace Markwardt.CultManager;

internal sealed class GlanceTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IGlance glance = null!;
    private IAttention attention = null!;
    private List<(int Person, Vector2 Position)> looks = null!;

    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        glance = rig.Get<IGlance>();
        attention = rig.Get<IAttention>();
        looks = [];
        attention.Looked += (person, position) => looks.Add((person, position));
    }

    [Test]
    public void NewsAboutSomebodyShowsThem()
    {
        Person person = rig.State.People[3];
        rig.Get<IFlock>().Join(person);
        JournalEntry joined = rig.State.Journal.First(entry => entry.Text.Contains("has joined"));
        // A plan under way must not take them as its target.
        attention.Prepare(MissionKind.Meeting, -1, [0]);

        glance.Leads(joined).ShouldBeTrue();
        glance.Follow(joined);

        attention.Page.ShouldBe(PageKind.Person);
        attention.Person.ShouldBe(person.Id);
        looks.ShouldBe([(person.Id, default)]);
    }

    [Test]
    public void NewsAboutAPlaceShowsIt()
    {
        Site park = rig.Session.Town.First(SiteKind.Park);
        rig.Get<IJournal>().Write("Something stirs.", Tone.Omen, site: park.Id);

        glance.Follow(rig.State.Journal[^1]);

        attention.Page.ShouldBe(PageKind.Site);
        attention.Site.ShouldBe(park.Id);
        looks.ShouldBe([(-1, park.Entrance.Center)]);
    }

    [Test]
    public void NewsFromAHomeIndoorsGoesIn()
    {
        rig.State.Cult.SanctumLevel = 1;
        int homed = 0;
        attention.Homed += () => homed++;
        rig.Get<IJournal>().Write("The kettle boils.", site: rig.Session.Town.Base(1).Id);

        glance.Follow(rig.State.Journal[^1]);

        homed.ShouldBe(1);
        looks.ShouldBeEmpty();
    }

    [Test]
    public void NewsAboutNothingOrNobodyLeftLeadsNowhere()
    {
        IJournal journal = rig.Get<IJournal>();
        journal.Write("The wind turns.");
        glance.Leads(rig.State.Journal[^1]).ShouldBeFalse();

        rig.State.People[3].Gone = true;
        journal.Write("Gone.", person: 3);
        glance.Leads(rig.State.Journal[^1]).ShouldBeFalse();

        glance.Follow(rig.State.Journal[^1]);
        looks.ShouldBeEmpty();
    }

    [Test]
    public void AFightSaysWhereItIs()
    {
        Person defender = rig.State.People[3];
        rig.Get<IFlock>().Join(defender);
        Site park = rig.Session.Town.First(SiteKind.Park);

        rig.Get<IBattlefield>().Start(0, park.Id, [defender.Id], 2, 0);

        rig.State.Journal[^1].Site.ShouldBe(park.Id);
    }
}
