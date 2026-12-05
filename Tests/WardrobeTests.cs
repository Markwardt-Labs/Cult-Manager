namespace Markwardt.CultManager;

/// <summary>
/// Tests for what people have on.
/// </summary>
internal sealed class WardrobeTests(Node testScene) : TestClass(testScene)
{
    private GameRig rig = null!;
    private IWardrobe wardrobe = null!;

    /// <summary>
    /// Sets up a game.
    /// </summary>
    [Setup]
    public void Setup()
    {
        rig = new GameRig();
        wardrobe = rig.Get<IWardrobe>();
    }

    /// <summary>
    /// The uniform is for the job, and each other thing done has its own clothes.
    /// </summary>
    [Test]
    public void SomebodyDressesForWhatTheyAreDoing()
    {
        Person officer = rig.State.People.First(person => person.Role == Role.Officer);

        Dressed(officer, Activity.Patrolling, officer.Work).ShouldBe(Outfit.Work);
        int uniform = wardrobe.Look(officer);
        Dressed(officer, Activity.Relaxing, rig.Session.Town.First(SiteKind.Park).Id).ShouldBe(Outfit.Street);
        int street = wardrobe.Look(officer);
        Dressed(officer, Activity.AtHome, officer.Home).ShouldBe(Outfit.Home);
        int home = wardrobe.Look(officer);
        Dressed(officer, Activity.Sleeping, officer.Home).ShouldBe(Outfit.Night);
        int night = wardrobe.Look(officer);
        Dressed(officer, Activity.Relaxing, rig.Session.Town.First(SiteKind.Gym).Id).ShouldBe(Outfit.Sport);

        uniform.ShouldBe(officer.Look);
        new[] { uniform, street, home, night, wardrobe.Look(officer) }.ShouldBeUnique();

        // Still on the way to bed, they are not yet in pyjamas.
        Dressed(officer, Activity.Sleeping, officer.Home);
        officer.Path.Enqueue(officer.Position + Vector2.One);
        wardrobe.Wearing(officer).ShouldBe(Outfit.Street);
    }

    /// <summary>
    /// The cult's robes and the cells go over whatever the day would have had them wear.
    /// </summary>
    [Test]
    public void RobesAndCellsComeBeforeTheDay()
    {
        Person member = rig.State.People.First(person => person.Role == Role.Drifter);
        rig.Get<IFlock>().Join(member);
        Dressed(member, Activity.Gathering, rig.Session.Town.First(SiteKind.Park).Id).ShouldBe(Outfit.Street);

        rig.Cult.Relics.Add(Relic.BlackCodex);
        wardrobe.Wearing(member).ShouldBe(Outfit.Robe);

        member.JailedUntil = rig.State.Minutes + 60;
        wardrobe.Wearing(member).ShouldBe(Outfit.Jail);
    }

    /// <summary>
    /// The game finds the outfits by the order the generator draws them in, so the last of one ends the other.
    /// </summary>
    [Test]
    public void TheLastOutfitEndsThePeopleSheet()
    {
        Person fire = rig.State.People.First(person => person.Role == Role.Firefighter);
        fire.Look = 7;
        Dressed(fire, Activity.Working, fire.Work).ShouldBe(Outfit.Work);

        // Three blocks of appearances side by side, four rows of twenty pixels to each appearance.
        int appearances = ResourceLoader.Load<Texture2D>("res://Assets/Characters/People.png").GetHeight() / 80 * 3;
        wardrobe.Look(fire).ShouldBe(appearances - 1);
    }

    private Outfit Dressed(Person person, Activity activity, int site)
    {
        person.Path.Clear();
        (person.Activity, person.At) = (activity, site);
        return wardrobe.Wearing(person);
    }
}
