namespace Markwardt.CultManager;

/// <summary>
/// Turns real time into game time.
/// </summary>
internal interface IGameClock
{
    /// <summary>
    /// Raised each time a new hour begins.
    /// </summary>
    event Action<int>? HourPassed;

    /// <summary>
    /// Raised each time a new day begins.
    /// </summary>
    event Action<int>? DayPassed;

    /// <summary>
    /// Gets or sets how fast time runs: 0 is stopped, 1 is normal.
    /// </summary>
    int Speed { get; set; }

    /// <summary>
    /// Gets how many game minutes pass in a real second at normal speed.
    /// </summary>
    double Rate { get; }

    /// <summary>
    /// Gets the speed of the fast forward.
    /// </summary>
    int Fast { get; }

    /// <summary>
    /// Gets the speed of the fastest forward.
    /// </summary>
    int Fastest { get; }

    /// <summary>
    /// Moves the game time on.
    /// </summary>
    /// <param name="seconds">Real seconds that passed.</param>
    /// <returns>Game minutes that passed.</returns>
    double Advance(double seconds);
}

/// <inheritdoc />
internal sealed class GameClock(IGameSession session) : IGameClock
{
    /// <inheritdoc />
    public event Action<int>? HourPassed;

    /// <inheritdoc />
    public event Action<int>? DayPassed;

    /// <inheritdoc />
    public int Speed
    {
        get;
        set
        {
            field = value;
            if (session.Active)
            {
                session.State.Paused = value == 0;
            }
        }
    } = 1;

    /// <inheritdoc />
    public double Rate { get; } = 1440.0 / (2 * 60 * 60);

    /// <inheritdoc />
    public int Fast { get; } = 10;

    /// <inheritdoc />
    public int Fastest { get; } = 60;

    /// <inheritdoc />
    public double Advance(double seconds)
    {
        GameState state = session.State;
        double minutes = seconds * Rate * Speed;
        int hourBefore = (int)(state.Minutes / 60);
        int dayBefore = state.Day;
        state.Minutes += minutes;
        for (int hour = hourBefore + 1; hour <= (int)(state.Minutes / 60); hour++)
        {
            HourPassed?.Invoke(hour % 24);
        }

        if (state.Day != dayBefore)
        {
            DayPassed?.Invoke(state.Day);
        }

        return minutes;
    }
}
