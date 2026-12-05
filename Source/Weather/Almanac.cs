namespace Markwardt.CultManager;

/// <summary>
/// What the day of the week and the sky mean for the cult.
/// </summary>
internal interface IAlmanac
{
    /// <summary>
    /// Gets whether the Saturday market is filling the square.
    /// </summary>
    bool Market { get; }

    /// <summary>
    /// Gets words about today: the day, the sky and what they change.
    /// </summary>
    string Words { get; }

}

/// <inheritdoc />
internal sealed class Almanac(IGameSession session, IWeather weather) : IAlmanac
{
    private readonly int opens = 9 * 60;
    private readonly int closes = 15 * 60;

    /// <inheritdoc />
    public bool Market => session.State.Weekday == Weekday.Saturday && session.State.Clock >= opens && session.State.Clock < closes && weather.Now != Sky.Rain;

    /// <inheritdoc />
    public string Words
    {
        get
        {
            GameState state = session.State;
            Sky sky = weather.Now;
            double until = weather.Changes % 1440;
            string clear = $"{(int)until / 60:00}:{(int)until % 60:00}";
            List<string> lines = [$"{state.Weekday}. {sky switch { Sky.Rain => $"Rain until {clear}.", Sky.Fog => $"Fog until {clear}.", _ => "Clear." }}"];
            if (sky == Sky.Rain)
            {
                lines.Add("Open places are nearly empty.");
            }

            if (Market)
            {
                lines.Add($"Market in the square until {closes / 60}:00.");
            }
            else if (state.Weekday == Weekday.Saturday && state.Clock < opens)
            {
                lines.Add($"Market in the square from {opens / 60}:00, if it stays dry.");
            }

            return string.Join('\n', lines);
        }
    }
}
