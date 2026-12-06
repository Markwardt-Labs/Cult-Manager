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
        fire.Look = 15;
        Dressed(fire, Activity.Working, fire.Work).ShouldBe(Outfit.Work);

        // Three blocks of appearances side by side, four rows of twenty pixels to each appearance; the sheet is
        // filled out to whole rows of blocks, so the last outfit ends it to within two.
        int appearances = ResourceLoader.Load<Texture2D>("res://Assets/Characters/People.png").GetHeight() / 80 * 3;
        wardrobe.Look(fire).ShouldBeInRange(appearances - 3, appearances - 1);
    }

    /// <summary>
    /// A trade is worn by both sexes, in bodies and shades that differ from one person to the next.
    /// </summary>
    [Test]
    public void EveryTradeHasMenAndWomenAndNoTwoAreQuiteAlike()
    {
        Person[] clerks = [.. rig.State.People.Where(person => person.Role == Role.Clerk)];
        clerks.Select(person => person.Gender).Distinct().Count().ShouldBe(2);
        clerks.Where(person => person.Gender == Gender.Female).ShouldAllBe(person => person.Look >= 8 && person.Look < 16);
        clerks.Where(person => person.Gender == Gender.Male).ShouldAllBe(person => person.Look < 8);

        Person[] officers = [.. rig.State.People.Where(person => person.Role == Role.Officer)];
        foreach (Person officer in officers)
        {
            Dressed(officer, Activity.Patrolling, officer.Work);
        }

        officers.Select(wardrobe.Look).Distinct().Count().ShouldBeGreaterThan(4);
        officers.Select(wardrobe.Tint).Distinct().Count().ShouldBeGreaterThan(4);
        wardrobe.Tint(rig.State.Prophet).ShouldBe(Colors.White);
        rig.State.People.Where(person => person.Role == Role.Retiree).ShouldAllBe(person => person.Look == 6 || person.Look == 14);
    }

    private Outfit Dressed(Person person, Activity activity, int site)
    {
        person.Path.Clear();
        (person.Activity, person.At) = (activity, site);
        return wardrobe.Wearing(person);
    }
}
