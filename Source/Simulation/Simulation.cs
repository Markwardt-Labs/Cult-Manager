namespace Markwardt.CultManager;

/// <summary>
/// Drives the whole game forward, in a fixed order.
/// </summary>
internal interface ISimulation
{
    /// <summary>
    /// Gets whether something on screen is holding time still.
    /// </summary>
    bool Held { get; }

    /// <summary>
    /// Holds time still until released; holds are counted.
    /// </summary>
    void Hold();

    /// <summary>
    /// Releases one hold.
    /// </summary>
    void Release();

    /// <summary>
    /// Clears every hold, for a new screen.
    /// </summary>
    void Reset();

    /// <summary>
    /// Moves the game on.
    /// </summary>
    /// <param name="seconds">Real seconds that passed.</param>
    void Tick(double seconds);
}

/// <inheritdoc />
internal sealed class Simulation : ISimulation
{
    private readonly IGameSession session;
    private readonly IGameClock clock;
    private readonly ITownLife life;
    private readonly IMissionBoard board;
    private readonly IDutyWork work;
    private readonly ICourtship courtship;
    private readonly IEncounters encounters;
    private readonly IBattlefield battlefield;
    private readonly IProgression progression;
    private readonly IRoadway roadway;
    private readonly IPreferenceStore preferences;
    private readonly IPoliceWork police;
    private readonly ISkyWatch skies;
    private readonly IEntourage entourage;
    private int holds;
    private bool alarmed;
    private bool completed;

    /// <summary>
    /// Initializes a new instance of the <see cref="Simulation"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="clock">Time.</param>
    /// <param name="life">Movement.</param>
    /// <param name="board">Missions.</param>
    /// <param name="battlefield">Fights.</param>
    /// <param name="progression">Reputation levels.</param>
    /// <param name="roadway">Traffic.</param>
    /// <param name="daily">Accounts.</param>
    /// <param name="police">The law.</param>
    /// <param name="happenings">Chance events.</param>
    /// <param name="duties">The evening report of duties.</param>
    /// <param name="work">The work of duties.</param>
    /// <param name="signals">Word of trouble.</param>
    /// <param name="preferences">What the player wants done about trouble.</param>
    /// <param name="encounters">Meetings face to face.</param>
    /// <param name="courtship">Those working down the list.</param>
    /// <param name="skies">Changes of weather.</param>
    /// <param name="entourage">The followers kept at the prophet's side.</param>
    /// <param name="conquest">The war beyond the valley.</param>
    public Simulation(IGameSession session, IGameClock clock, ITownLife life, IMissionBoard board, IBattlefield battlefield, IProgression progression, IRoadway roadway, IDailyRound daily, IPoliceWork police, IHappenings happenings, IDuties duties, IDutyWork work, ISignals signals, IPreferenceStore preferences, IEncounters encounters, ICourtship courtship, ISkyWatch skies, IEntourage entourage, IConquest conquest)
    {
        this.session = session;
        this.clock = clock;
        this.life = life;
        this.board = board;
        this.work = work;
        this.courtship = courtship;
        this.encounters = encounters;
        this.battlefield = battlefield;
        this.progression = progression;
        this.roadway = roadway;
        this.preferences = preferences;
        this.police = police;
        this.skies = skies;
        this.entourage = entourage;
        signals.Alarmed += () => alarmed = true;
        signals.Completed += () => completed = true;
        clock.DayPassed += _ =>
        {
            daily.Midnight();
            police.Midnight();
            conquest.Midnight();
        };
        clock.HourPassed += hour =>
        {
            daily.Hour();
            police.Hour(hour);
            duties.Hour(hour);
            happenings.Hour(hour);
            skies.Hour();
            conquest.Hour(hour);
        };
    }

    /// <inheritdoc />
    public bool Held => holds > 0;

    /// <inheritdoc />
    public void Hold()
        => holds++;

    /// <inheritdoc />
    public void Release()
        => holds = Math.Max(0, holds - 1);

    /// <inheritdoc />
    public void Reset()
        => holds = 0;

    /// <inheritdoc />
    public void Tick(double seconds)
    {
        if (!session.Active || Held)
        {
            return;
        }

        // What is done while paused, such as moving house, still counts at once.
        if (clock.Speed == 0)
        {
            progression.Check();
            police.Watch();
            return;
        }

        alarmed = false;
        completed = false;
        // A fight is watched at its own pace, however fast time was running.
        int speed = clock.Speed;
        if (battlefield.Current is not null)
        {
            clock.Speed = 1;
        }

        double step = Math.Min(seconds, 0.1);
        double minutes = clock.Advance(step);
        entourage.Update(minutes);
        life.Update(minutes);
        board.Update(minutes);
        courtship.Update();
        work.Update(minutes);
        encounters.Update(minutes);
        // One that has only just broken out is watched at its own pace from the first.
        if (battlefield.Current is not null)
        {
            clock.Speed = 1;
        }

        battlefield.Update(step * clock.Speed);
        progression.Check();
        police.Watch();
        roadway.Update(step * Math.Min(clock.Speed, 3));
        bool slow = (alarmed && preferences.Current.SlowOnTrouble) || (completed && preferences.Current.SlowOnDone);
        clock.Speed = slow ? 1 : speed;
    }
}
