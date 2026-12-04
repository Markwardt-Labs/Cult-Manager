namespace Markwardt.CultManager;

internal sealed class TimeTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void ADayLastsTwoRealHoursAtNormalSpeed()
    {
        GameRig rig = new();
        IGameClock clock = rig.Get<IGameClock>();
        clock.Speed = 1;

        clock.Advance(2 * 60 * 60).ShouldBe(1440, 0.001);
        rig.State.Day.ShouldBe(2);
    }

    [Test]
    public void PeopleWalkAtALifelikePaceOnScreen()
    {
        GameRig rig = new();
        IGameClock clock = rig.Get<IGameClock>();
        clock.Speed = 1;
        Person walker = rig.State.Prophet;
        Vector2 start = walker.Position;
        walker.Path = new Queue<GridCell>([GridCell.At(start).Offset(40, 0)]);

        rig.Get<ITownLife>().Update(clock.Advance(10));

        // Ten seconds of a brisk walk, in cells.
        walker.Position.DistanceTo(start).ShouldBe(14f, 0.1f);
    }

    [Test]
    public void FastForwardHurriesWalkingAlongWithTheClock()
    {
        GameRig rig = new();
        IGameClock clock = rig.Get<IGameClock>();
        clock.Speed = clock.Fast;
        Person walker = rig.State.Prophet;
        Vector2 start = walker.Position;
        walker.Path = new Queue<GridCell>([GridCell.At(start).Offset(40, 0)]);

        rig.Get<ITownLife>().Update(clock.Advance(1));

        walker.Position.DistanceTo(start).ShouldBe(14f, 0.1f);
    }

    [Test]
    public void SpellsOfBattleComeBackWithinSeconds()
    {
        GameRig rig = new();
        double rate = rig.Get<IGameClock>().Rate;

        foreach (SpellDefinition spell in rig.Get<ISorcery>().All.Where(spell => spell.Kind is SpellKind.Hex or SpellKind.Mend or SpellKind.Dread or SpellKind.Shade))
        {
            (spell.Cooldown / rate).ShouldBeInRange(3, 21);
        }
    }

    [Test]
    public void CarsKeepToATownPace()
    {
        GameRig rig = new();
        IRoadway roadway = rig.Get<IRoadway>();

        roadway.Update(0);

        roadway.Cars.ShouldNotBeEmpty();
        roadway.Cars.ShouldAllBe(car => car.Speed >= 4.5f && car.Speed <= 6f);
    }
}
