namespace Markwardt.CultManager;

internal sealed class VisualCoverageTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void EveryDutyIsActedOutExceptWhereAnotherSceneCarriesIt()
    {
        GameRig rig = new();
        IDutyCatalog catalog = rig.Get<IDutyCatalog>();
        DutyKind[] carried = [DutyKind.DoorKnocking, DutyKind.Befriend, DutyKind.Rite, DutyKind.Pickpocket];

        foreach (DutyKind kind in Enum.GetValues<DutyKind>().Except(carried))
        {
            catalog.Get(kind).Pose.ShouldNotBe(Pose.None, kind.ToString());
        }
    }

    [Test]
    public void EveryFavourShowsAnEffectInTheWorld()
    {
        foreach (PowerKind power in Enum.GetValues<PowerKind>())
        {
            GameRig rig = new();
            List<EffectKind> shown = [];
            rig.Get<ISignals>().Effected += (kind, _) => shown.Add(kind);
            IFlock flock = rig.Get<IFlock>();
            IHoldings holdings = rig.Get<IHoldings>();
            Person patient = rig.State.People.First(person => person.Role == Role.Retiree);
            flock.Join(patient);
            flock.Join(holdings.Head(rig.Session.Town.First(SiteKind.PoliceStation).Id)!);
            flock.Join(holdings.Head(rig.Session.Town.First(SiteKind.Clinic).Id)!);
            flock.Join(holdings.Head(rig.Session.Town.First(SiteKind.Newspaper).Id)!);
            flock.Join(holdings.Head(rig.Session.Town.First(SiteKind.RadioStation).Id)!);
            flock.Join(holdings.Head(rig.Session.Town.First(SiteKind.Supermarket).Id)!);
            flock.Join(holdings.Head(rig.Session.Town.First(SiteKind.Library).Id)!);
            flock.Join(holdings.Head(rig.Session.Town.First(SiteKind.Church).Id)!);
            rig.State.Followers.First().Loyalty = 40;
            rig.Cult.Heat = 50;
            rig.Cult.ElectionWon = true;
            flock.Jail(patient, 3);
            flock.Hurt(rig.State.Followers.First(person => person != patient), 3);

            holdings.Use(power).ShouldBeTrue(power.ToString());

            shown.ShouldNotBeEmpty(power.ToString());
        }
    }

    [Test]
    public void VeilShowsSmokeWhereTheProphetStands()
    {
        GameRig rig = new();
        List<EffectKind> shown = [];
        rig.Get<ISignals>().Effected += (kind, _) => shown.Add(kind);
        rig.Cult.Essence = 100;
        rig.Cult.DarkLevel = 1;
        rig.Cult.Heat = 50;

        rig.Get<ISorcery>().Cast(SpellKind.Veil).ShouldBeTrue();

        shown.ShouldContain(EffectKind.Smoke);
    }
}
