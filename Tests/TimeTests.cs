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
        walker.Path = new Queue<Vector2>([GridCell.At(start).Offset(40, 0).Center]);

        rig.Get<ITownLife>().Update(clock.Advance(10));

        // Ten seconds of a brisk walk, in cells.
        walker.Position.DistanceTo(start).ShouldBe(14f, 0.1f);
    }

    [Test]
    public void APausedGameIsRememberedAsSuch()
    {
        GameRig rig = new();
        IGameClock clock = rig.Get<IGameClock>();

        clock.Speed = 0;
        rig.State.Paused.ShouldBeTrue();

        clock.Speed = clock.Fast;
        rig.State.Paused.ShouldBeFalse();
    }

    [Test]
    public void FastForwardHurriesWalkingAlongWithTheClock()
    {
        GameRig rig = new();
        IGameClock clock = rig.Get<IGameClock>();
        clock.Speed = clock.Fast;
        Person walker = rig.State.Prophet;
        Vector2 start = walker.Position;
        walker.Path = new Queue<Vector2>([GridCell.At(start).Offset(40, 0).Center]);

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
    public void LengthsOfGameTimeAreSpelledOutRoundedUp()
    {
        0.0.Spelled.ShouldBe("0 min");
        44.2.Spelled.ShouldBe("45 min");
        60.0.Spelled.ShouldBe("1 h");
        130.0.Spelled.ShouldBe("2 h 10 min");
    }

    [Test]
    public void BadNewsEndsTheFastForwardUnlessThePlayerWouldRatherItDidNot()
    {
        GameRig rig = new();
        IGameClock clock = rig.Get<IGameClock>();
        ISimulation simulation = rig.Get<ISimulation>();
        IPreferenceStore preferences = rig.Get<IPreferenceStore>();
        rig.Cult.ReputationLevel = 5;
        rig.Cult.SanctumLevel = 2;

        // The rent falls due at midnight with nothing to pay it.
        rig.State.Minutes = 1439;
        clock.Speed = clock.Fastest;
        for (int tick = 0; tick < 100; tick++)
        {
            simulation.Tick(0.1);
        }

        rig.State.Day.ShouldBe(2);
        clock.Speed.ShouldBe(1);

        preferences.Change(preferences.Current with { SlowOnTrouble = false });
        rig.State.Minutes = (2 * 1440) - 1;
        clock.Speed = clock.Fastest;
        simulation.Tick(0.1);

        rig.State.Day.ShouldBe(3);
        clock.Speed.ShouldBe(clock.Fastest);
    }

    [Test]
    public void AFinishedOrderEndsTheFastForwardOnlyIfAskedTo()
    {
        foreach (bool asked in new[] { false, true })
        {
            GameRig rig = new();
            IGameClock clock = rig.Get<IGameClock>();
            IPreferenceStore preferences = rig.Get<IPreferenceStore>();
            preferences.Change(preferences.Current with { SlowOnDone = asked });
            rig.Cult.ReputationLevel = 5;
            rig.State.Minutes = 18 * 60;
            rig.Get<IFlock>().Join(rig.State.People.First(person => person.Role == Role.Student));
            rig.Get<IMissionBoard>().Order(MissionKind.Collection).ShouldBeNull();

            clock.Speed = clock.Fastest;
            for (int tick = 0; tick < 2000 && rig.State.Missions.Count > 0; tick++)
            {
                rig.Get<ISimulation>().Tick(0.1);
            }

            rig.State.Missions.ShouldBeEmpty();
            clock.Speed.ShouldBe(asked ? 1 : clock.Fastest);
        }
    }

    [Test]
    public void RitesCanBeCountedBeforeTheyAreHeld()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 2;
        rig.Cult.Funds = 20;
        IDuties duties = rig.Get<IDuties>();
        duties.Ready.ShouldBeEmpty();
        rig.Cult.SanctumLevel = 2;
        foreach (Person person in rig.State.People.Where(person => person.Role == Role.Drifter).Take(2))
        {
            person.Known = true;
            person.Confidence = rig.Get<IRecruiting>().Trust;
        }

        duties.Ready.Count.ShouldBe(2);
        rig.Cult.ReputationLevel = 1;
        duties.Ready.ShouldBeEmpty();
    }
}
